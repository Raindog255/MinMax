using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using MinMax.Application;
using MinMax.Application.Contracts;
using MinMax.Infrastructure.Entities;
using static MinMax.Tests.ApiFixture;

namespace MinMax.Tests;

public sealed class SessionApiTests : IDisposable
{
    private readonly ApiFixture _api = new();

    public void Dispose() => _api.Dispose();

    [Fact]
    public async Task Everyone_sees_only_their_own_workouts_in_history_progress_and_heatmap()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var sister = await _api.JoinAsync(household, "Sis");
        var brother = await _api.JoinAsync(household, "Bro");
        var mine = await RunAsync(household, plan, reps: 5);
        var hers = await RunAsync(sister, plan, reps: 10);

        await AssertSeesAsync(household, mine.Id, volume: 500m);
        await AssertSeesAsync(sister, hers.Id, volume: 1000m);
        await AssertSeesAsync(brother, null, volume: 0m);
    }

    [Fact]
    public async Task Workouts_with_no_owner_belong_to_the_household_account()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var sister = await _api.JoinAsync(household, "Sis");
        var id = Guid.NewGuid();
        await _api.WithDbAsync(async db =>
        {
            var now = DateTimeOffset.UtcNow;
            db.Sessions.Add(new Session
            {
                Id = id,
                RegimenDayId = plan.DayId,
                StartedAt = now,
                CompletedAt = now,
                Status = SessionStatus.Completed,
                Sets = [new SessionSet { Id = Guid.NewGuid(), ExerciseId = plan.ExerciseId, SetIndex = 1, Reps = 5, Weight = 100m, Completed = true, LoggedAt = now }]
            });
            await db.SaveChangesAsync();
        });

        await AssertSeesAsync(household, id, volume: 500m);
        Assert.Equal(HttpStatusCode.OK, (await household.GetAsync($"/sessions/{id}")).StatusCode);
        await AssertSeesAsync(sister, null, volume: 0m);
        Assert.Equal(HttpStatusCode.NotFound, (await sister.GetAsync($"/sessions/{id}")).StatusCode);
    }

    [Theory]
    [InlineData("household", "sister")]
    [InlineData("sister", "household")]
    [InlineData("sister", "brother")]
    public async Task Another_persons_workout_cannot_be_read_or_changed_by_id(string owner, string other)
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var people = new Dictionary<string, HttpClient>
        {
            ["household"] = household,
            ["sister"] = await _api.JoinAsync(household, "Sis"),
            ["brother"] = await _api.JoinAsync(household, "Bro")
        };
        var session = await StartAsync(people[owner], plan);
        var set = session.Sets[0];
        var intruder = people[other];

        HttpResponseMessage[] attempts =
        [
            await intruder.GetAsync($"/sessions/{session.Id}"),
            await intruder.PutAsJsonAsync($"/sessions/{session.Id}/sets/{set.Id}", Log(reps: 99)),
            await intruder.PostAsJsonAsync($"/sessions/{session.Id}/complete", new CompleteSessionRequest("mine now")),
            await intruder.PostAsync($"/sessions/{session.Id}/abandon", null),
            await intruder.PostAsync($"/sessions/{session.Id}/skip-warmup", null)
        ];
        Assert.All(attempts, response => Assert.Equal(HttpStatusCode.NotFound, response.StatusCode));

        // The API has no way to delete a workout, for anyone.
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await people[owner].DeleteAsync($"/sessions/{session.Id}")).StatusCode);

        // A set can't be reached through a workout of the intruder's own either.
        var own = await StartAsync(intruder, plan);
        Assert.Equal(HttpStatusCode.NotFound, (await intruder.PutAsJsonAsync($"/sessions/{own.Id}/sets/{set.Id}", Log(reps: 99))).StatusCode);

        var after = (await people[owner].GetFromJsonAsync<SessionDetailDto>($"/sessions/{session.Id}"))!;
        Assert.Equal("in_progress", after.Status);
        Assert.Null(after.Notes);
        Assert.False(after.Sets[0].Completed);
    }

    [Fact]
    public async Task Open_workouts_and_last_time_stay_separate()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var sister = await _api.JoinAsync(household, "Sis");
        await RunAsync(sister, plan, reps: 10);
        var hers = await StartAsync(sister, plan);

        Assert.Equal(HttpStatusCode.NoContent, (await household.GetAsync("/sessions/in-progress")).StatusCode);
        var last = await household.GetFromJsonAsync<ExerciseLastPerformanceDto>($"/exercises/{plan.ExerciseId}/last-performance");
        Assert.Empty(last!.LastSets);
        Assert.NotEqual(hers.Id, (await StartAsync(household, plan)).Id);
    }

    [Fact]
    public async Task Planned_rpe_and_percent_are_targets_and_never_logged_by_themselves()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var session = await StartAsync(household, plan);

        Assert.All(session.Sets, set =>
        {
            Assert.Null(set.Rpe);
            Assert.Null(set.Percent1Rm);
            Assert.Equal(8m, set.TargetRpe);
            Assert.Equal(75m, set.TargetPercent1Rm);
        });

        var first = session.Sets[0].Id;
        var logged = await Read<SessionDetailDto>(await household.PutAsJsonAsync($"/sessions/{session.Id}/sets/{first}", Log(reps: 5)));
        Assert.True(logged.Sets[0].Completed);
        Assert.Null(logged.Sets[0].Rpe);
        Assert.Null(logged.Sets[0].Percent1Rm);

        // Rating it afterwards keeps the time it was done.
        var rated = await Read<SessionDetailDto>(await household.PutAsJsonAsync($"/sessions/{session.Id}/sets/{first}", Log(reps: 5) with { Rpe = 9m }));
        Assert.Equal(9m, rated.Sets[0].Rpe);
        Assert.Equal(logged.Sets[0].LoggedAt, rated.Sets[0].LoggedAt);
    }

    [Fact]
    public async Task Timed_and_cardio_sets_carry_their_targets_and_what_was_logged()
    {
        var household = await _api.HouseholdAsync();
        var plan = await TimedPlanAsync(household);
        var session = await StartAsync(household, new Plan(plan.RegimenId, plan.DayId, plan.BikeId));
        var hang = session.Sets.Single(set => set.ExerciseId == plan.HangId);
        var ride = session.Sets.Single(set => set.ExerciseId == plan.BikeId);

        Assert.Equal((ExerciseKinds.Timed, 45, null), (hang.ExerciseKind, hang.TargetDurationSeconds, hang.DurationSeconds));
        Assert.Equal((ExerciseKinds.Cardio, 1200, 8000m), (ride.ExerciseKind, ride.TargetDurationSeconds, ride.TargetDistanceMeters));

        await LogAsync(household, session, hang, Work(seconds: 52));
        await LogAsync(household, session, ride, Work(seconds: 1230, meters: 8100m, heartRate: 141, rpe: 6m));
        var done = await Read<SessionDetailDto>(await household.PostAsJsonAsync($"/sessions/{session.Id}/complete", new CompleteSessionRequest(null)));

        var logged = done.Sets.Single(set => set.Id == ride.Id);
        Assert.Equal((1230, 8100m, 141, 6m), (logged.DurationSeconds, logged.DistanceMeters, logged.HeartRate, logged.Rpe));
        Assert.Equal(52, done.Sets.Single(set => set.Id == hang.Id).DurationSeconds);

        // A hold isn't cardio, so only the ride counts toward the totals.
        var summary = Assert.Single((await household.GetFromJsonAsync<List<SessionSummaryDto>>("/sessions"))!);
        Assert.Equal((1230, 8100m, 0m), (summary.CardioSeconds, summary.CardioMeters, summary.Volume));

        var progress = (await household.GetFromJsonAsync<ProgressDto>($"/progress?exerciseId={plan.BikeId}"))!;
        Assert.Equal(1230, Assert.Single(progress.SessionVolume).CardioSeconds);
        var point = Assert.Single(progress.ExerciseTrend);
        Assert.Equal((1230, 8100m, 141), (point.TotalSeconds, point.DistanceMeters, point.AvgHeartRate));

        var heat = (await household.GetFromJsonAsync<MuscleHeatDto>("/progress/muscle-heat"))!;
        Assert.Equal((double)MuscleHeatAnalytics.CardioStimulus(1230, 6m), heat.Regions.Single(item => item.Slug == "quads").Heat, tolerance: 1d);
        Assert.Equal((double)MuscleHeatAnalytics.SetStimulus(null, null, null, null, 52), heat.Regions.Single(item => item.Slug == "forearms").Heat, tolerance: 1d);
    }

    [Theory]
    [InlineData(0, null, null)]
    [InlineData(90000, null, null)]
    [InlineData(600, -5.0, null)]
    [InlineData(600, null, 20)]
    [InlineData(600, null, 300)]
    public async Task Impossible_times_distances_and_heart_rates_are_rejected(int seconds, double? meters, int? heartRate)
    {
        var household = await _api.HouseholdAsync();
        var plan = await TimedPlanAsync(household);
        var session = await StartAsync(household, new Plan(plan.RegimenId, plan.DayId, plan.BikeId));

        var response = await household.PutAsJsonAsync(
            $"/sessions/{session.Id}/sets/{session.Sets[0].Id}", Work(seconds, (decimal?)meters, heartRate));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Changing_an_exercises_type_keeps_logged_sets_and_drops_targets_that_no_longer_fit()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var before = await RunAsync(household, plan, reps: 5);
        var exercise = (await household.GetFromJsonAsync<ExerciseDto>($"/exercises/{plan.ExerciseId}"))!;
        Assert.Equal(ExerciseKinds.Strength, exercise.Kind);

        var invalid = await household.PutAsJsonAsync($"/exercises/{exercise.Id}", new UpdateExerciseRequest(exercise.Name, null, 90, null, Kind: "yoga"));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var timed = await Read<ExerciseDto>(await household.PutAsJsonAsync(
            $"/exercises/{exercise.Id}", new UpdateExerciseRequest(exercise.Name, null, 90, null, Kind: ExerciseKinds.Timed)));
        Assert.Equal(ExerciseKinds.Timed, timed.Kind);

        // A client that doesn't know about types leaves it alone.
        var renamed = await Read<ExerciseDto>(await household.PutAsJsonAsync(
            $"/exercises/{exercise.Id}", new UpdateExerciseRequest("Pause bench", null, 90, null)));
        Assert.Equal(ExerciseKinds.Timed, renamed.Kind);

        var old = (await household.GetFromJsonAsync<SessionDetailDto>($"/sessions/{before.Id}"))!;
        Assert.Equal(5, old.Sets[0].Reps);
        var next = await StartAsync(household, plan);
        Assert.All(next.Sets, set => Assert.Null(set.TargetReps));
    }

    [Fact]
    public async Task Duplicating_a_day_copies_time_and_distance()
    {
        var household = await _api.HouseholdAsync();
        var plan = await TimedPlanAsync(household);

        var copy = await Read<RegimenDetailDto>(await household.PostAsync($"/regimens/{plan.RegimenId}/days/{plan.DayId}/duplicate", null));

        var ride = copy.Days.Single(day => day.Id != plan.DayId).Exercises.Single(item => item.ExerciseId == plan.BikeId);
        Assert.Equal((1200, 8000m, ExerciseKinds.Cardio), (ride.TargetDurationSeconds, ride.TargetDistanceMeters, ride.ExerciseKind));
    }

    [Fact]
    public async Task Warmups_come_first_and_carry_no_load_or_rest()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var day = await AddWarmupsAsync(household, plan);

        Assert.Equal([true, true, false], day.Exercises.Select(item => item.IsWarmup));
        var pushUps = day.Exercises[0];
        Assert.Equal((2, 10, "Slow"), (pushUps.TargetSets, pushUps.TargetReps, pushUps.Notes));
        AssertNoLoad(pushUps);

        var saved = await Read<RegimenDetailDto>(await household.PutAsJsonAsync(
            $"/regimens/{plan.RegimenId}/days/{plan.DayId}/exercises/{pushUps.Id}",
            new UpdateRegimenExerciseRequest(plan.ExerciseId, 3, 12, null, null, 100m, 8m, 75m, 90, null, TargetDistanceMeters: 50m)));
        var edited = saved.Days[0].Exercises[0];
        Assert.Equal((true, 3, 12), (edited.IsWarmup, edited.TargetSets, edited.TargetReps));
        AssertNoLoad(edited);

        // The exercise's own default rest must not bring a timer back.
        var session = await StartAsync(household, plan);
        Assert.Equal([true, true, true, true, false, false], session.Sets.Select(set => set.IsWarmup));
        Assert.All(session.Sets.Take(4), set => Assert.Null(set.PrescribedRestSeconds));
        Assert.All(session.Sets.Skip(4), set => Assert.Equal(90, set.PrescribedRestSeconds));
        Assert.All(session.Sets.Take(4), set => Assert.Null(set.Reps));

        static void AssertNoLoad(RegimenExerciseDto item) => Assert.Equal(
            (null, null, null, null, null),
            (item.TargetWeight, item.TargetRpe, item.TargetPercent1Rm, item.RestSeconds, item.TargetDistanceMeters));
    }

    [Fact]
    public async Task Warmups_show_in_the_workout_but_count_nowhere()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var day = await AddWarmupsAsync(household, plan);
        var session = await StartAsync(household, plan);
        var stretch = session.Sets.Single(set => set.ExerciseKind == ExerciseKinds.Timed);

        await LogAsync(household, session, session.Sets[0], Done);
        await LogAsync(household, session, stretch, Done with { DurationSeconds = 34 });
        await LogAsync(household, session, session.Sets[3], Log(reps: 5));
        var done = await Read<SessionDetailDto>(await household.PostAsJsonAsync($"/sessions/{session.Id}/complete", new CompleteSessionRequest(null)));

        Assert.Equal((true, 34), (done.Sets.Single(set => set.Id == stretch.Id).Completed, done.Sets.Single(set => set.Id == stretch.Id).DurationSeconds));
        Assert.Equal(2, done.Sets.Count(set => set is { IsWarmup: true, Completed: true }));

        var summary = Assert.Single((await household.GetFromJsonAsync<List<SessionSummaryDto>>("/sessions"))!);
        Assert.Equal((2, 1), (summary.SetCount, summary.CompletedSetCount));
        Assert.Equal(1, Assert.Single((await household.GetFromJsonAsync<ProgressDto>("/progress"))!.SessionVolume).CompletedSets);

        // Bench is both a warmup and an exercise here; only the exercise sets count.
        await AssertSeesAsync(household, session.Id, volume: 500m);
        var last = (await household.GetFromJsonAsync<ExerciseLastPerformanceDto>($"/exercises/{plan.ExerciseId}/last-performance"))!;
        Assert.All(last.LastSets, set => Assert.False(set.IsWarmup));
        var stretched = (await household.GetFromJsonAsync<ExerciseLastPerformanceDto>($"/exercises/{day.Exercises[1].ExerciseId}/last-performance"))!;
        Assert.Empty(stretched.LastSets);
    }

    [Fact]
    public async Task Skipping_the_warmup_leaves_finished_sets_and_exercises_alone()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        await AddWarmupsAsync(household, plan);
        var session = await StartAsync(household, plan);
        await LogAsync(household, session, session.Sets[0], Done);

        var after = await Read<SessionDetailDto>(await household.PostAsync($"/sessions/{session.Id}/skip-warmup", null));

        Assert.Equal([false, true, true, false, false], after.Sets.Select(set => set.Skipped));
        Assert.Equal([true, false, false, false, false], after.Sets.Select(set => set.Completed));

        await household.PostAsJsonAsync($"/sessions/{session.Id}/complete", new CompleteSessionRequest(null));
        Assert.Equal(HttpStatusCode.BadRequest, (await household.PostAsync($"/sessions/{session.Id}/skip-warmup", null)).StatusCode);
    }

    [Fact]
    public async Task Warmups_are_copied_with_their_day_and_keep_their_order()
    {
        var household = await _api.HouseholdAsync();
        var plan = await PlanAsync(household);
        var day = await AddWarmupsAsync(household, plan);
        Guid[] order = [day.Exercises[1].Id, day.Exercises[0].Id, day.Exercises[2].Id];
        var moved = await Read<RegimenDetailDto>(await household.PutAsJsonAsync(
            $"/regimens/{plan.RegimenId}/days/{plan.DayId}/exercises/reorder", new ReorderExercisesRequest(order)));
        Assert.Equal(order, moved.Days[0].Exercises.Select(item => item.Id));

        var copied = await Read<RegimenDetailDto>(await household.PostAsync($"/regimens/{plan.RegimenId}/days/{plan.DayId}/duplicate", null));

        var copy = copied.Days.Single(item => item.Id != plan.DayId);
        Assert.Equal(
            moved.Days[0].Exercises.Select(item => (item.ExerciseId, item.IsWarmup, item.TargetSets, item.TargetDurationSeconds)),
            copy.Exercises.Select(item => (item.ExerciseId, item.IsWarmup, item.TargetSets, item.TargetDurationSeconds)));
    }

    [Fact]
    public async Task Distance_unit_is_saved_and_checked()
    {
        var household = await _api.HouseholdAsync();
        var settings = (await household.GetFromJsonAsync<AppSettingsDto>("/settings"))!;
        Assert.Equal(Distance.Miles, settings.DistanceUnit);

        var saved = await Read<AppSettingsDto>(await household.PutAsJsonAsync("/settings", new UpdateAppSettingsRequest(null, null, null, Distance.Kilometers)));
        Assert.Equal((Distance.Kilometers, settings.WeightUnit), (saved.DistanceUnit, saved.WeightUnit));
        var invalid = await household.PutAsJsonAsync("/settings", new UpdateAppSettingsRequest(null, null, null, "furlong"));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    /// <summary>Checked off: no numbers.</summary>
    private static UpdateSessionSetRequest Done => new(null, null, null, null, Completed: true, Skipped: false, null);

    /// <summary>Adds two sets of the plan's own exercise and a stretch as the warmup, after the exercise is already there.</summary>
    private static async Task<RegimenDayDto> AddWarmupsAsync(HttpClient caller, Plan plan)
    {
        var stretch = await Read<ExerciseDto>(await caller.PostAsJsonAsync("/exercises",
            new CreateExerciseRequest("Hip stretch", null, 60, null, null, ExerciseKinds.Timed)));
        var url = $"/regimens/{plan.RegimenId}/days/{plan.DayId}/exercises";
        await Read<RegimenDetailDto>(await caller.PostAsJsonAsync(url,
            new CreateRegimenExerciseRequest(plan.ExerciseId, 2, 10, null, null, 100m, 8m, 75m, 90, "Slow", IsWarmup: true)));
        var saved = await Read<RegimenDetailDto>(await caller.PostAsJsonAsync(url,
            new CreateRegimenExerciseRequest(stretch.Id, 1, null, null, null, null, null, null, null, null, TargetDurationSeconds: 30, IsWarmup: true)));
        return saved.Days[0];
    }

    private static UpdateSessionSetRequest Work(int seconds, decimal? meters = null, int? heartRate = null, decimal? rpe = null) =>
        new(null, null, rpe, null, Completed: true, Skipped: false, null, seconds, meters, heartRate);

    private static async Task LogAsync(HttpClient caller, SessionDetailDto session, SessionSetDto set, UpdateSessionSetRequest request) =>
        await Read<SessionDetailDto>(await caller.PutAsJsonAsync($"/sessions/{session.Id}/sets/{set.Id}", request));

    private static async Task<TimedPlan> TimedPlanAsync(HttpClient caller)
    {
        var muscles = (await caller.GetFromJsonAsync<List<MuscleGroupDto>>("/muscle-groups"))!.ToDictionary(item => item.Slug, item => item.Id);
        var hang = await Read<ExerciseDto>(await caller.PostAsJsonAsync("/exercises", new CreateExerciseRequest(
            "Dead hang", null, 90, null, [new ExerciseMuscleInput(muscles["forearms"], "primary", 1m)], ExerciseKinds.Timed)));
        var bike = await Read<ExerciseDto>(await caller.PostAsJsonAsync("/exercises", new CreateExerciseRequest(
            "Exercise bike", null, null, null, [new ExerciseMuscleInput(muscles["quads"], "primary", 1m)], ExerciseKinds.Cardio)));
        var regimen = await Read<RegimenDetailDto>(await caller.PostAsJsonAsync("/regimens", new CreateRegimenRequest("Plan", null)));
        regimen = await Read<RegimenDetailDto>(await caller.PostAsJsonAsync($"/regimens/{regimen.Id}/days", new CreateRegimenDayRequest("Engine", null)));
        var day = regimen.Days[0].Id;
        foreach (var request in new[]
        {
            new CreateRegimenExerciseRequest(hang.Id, 1, null, null, null, null, null, null, null, null, TargetDurationSeconds: 45),
            new CreateRegimenExerciseRequest(bike.Id, 1, null, null, null, null, null, null, null, null, TargetDurationSeconds: 1200, TargetDistanceMeters: 8000m)
        })
        {
            await Read<RegimenDetailDto>(await caller.PostAsJsonAsync($"/regimens/{regimen.Id}/days/{day}/exercises", request));
        }

        return new TimedPlan(regimen.Id, day, hang.Id, bike.Id);
    }

    private sealed record TimedPlan(Guid RegimenId, Guid DayId, Guid HangId, Guid BikeId);

    private static UpdateSessionSetRequest Log(int reps) => new(reps, 100m, null, null, Completed: true, Skipped: false, null);

    private static async Task AssertSeesAsync(HttpClient caller, Guid? sessionId, decimal volume)
    {
        Guid[] expected = sessionId is Guid id ? [id] : [];

        var history = (await caller.GetFromJsonAsync<List<SessionSummaryDto>>("/sessions"))!;
        Assert.Equal(expected, history.Select(item => item.Id));

        var progress = (await caller.GetFromJsonAsync<ProgressDto>("/progress"))!;
        Assert.Equal(expected, progress.SessionVolume.Select(item => item.SessionId));
        Assert.Equal(volume, progress.SessionVolume.Sum(item => item.Volume));
        Assert.Equal(expected, progress.ExerciseTrend.Select(item => item.SessionId));
        Assert.Equal(expected.Length, progress.Exercises.Count);

        // No RPE and no %1RM logged, so each set scores its volume at the default effort.
        var heat = (await caller.GetFromJsonAsync<MuscleHeatDto>("/progress/muscle-heat"))!;
        Assert.Equal((double)(volume * MuscleHeatAnalytics.DefaultRpeFactor), heat.Regions.Sum(item => item.Heat), 0);
    }

    private static async Task<SessionDetailDto> StartAsync(HttpClient caller, Plan plan) =>
        await Read<SessionDetailDto>(await caller.PostAsJsonAsync("/sessions", new StartSessionRequest(plan.DayId, null)));

    /// <summary>Logs one set and finishes, leaving the second set open.</summary>
    private static async Task<SessionDetailDto> RunAsync(HttpClient caller, Plan plan, int reps)
    {
        var session = await StartAsync(caller, plan);
        await Read<SessionDetailDto>(await caller.PutAsJsonAsync($"/sessions/{session.Id}/sets/{session.Sets[0].Id}", Log(reps)));
        return await Read<SessionDetailDto>(await caller.PostAsJsonAsync($"/sessions/{session.Id}/complete", new CompleteSessionRequest(null)));
    }

    private static async Task<Plan> PlanAsync(HttpClient caller)
    {
        var chest = (await caller.GetFromJsonAsync<List<MuscleGroupDto>>("/muscle-groups"))!.First(item => item.Slug == "chest");
        var exercise = await Read<ExerciseDto>(await caller.PostAsJsonAsync("/exercises",
            new CreateExerciseRequest("Bench Press", null, 90, null, [new ExerciseMuscleInput(chest.Id, "primary", 1m)])));
        var regimen = await Read<RegimenDetailDto>(await caller.PostAsJsonAsync("/regimens", new CreateRegimenRequest("Plan", null)));
        regimen = await Read<RegimenDetailDto>(await caller.PostAsJsonAsync($"/regimens/{regimen.Id}/days", new CreateRegimenDayRequest("Push", null)));
        var day = regimen.Days[0].Id;
        await Read<RegimenDetailDto>(await caller.PostAsJsonAsync($"/regimens/{regimen.Id}/days/{day}/exercises",
            new CreateRegimenExerciseRequest(exercise.Id, 2, 5, null, null, 100m, 8m, 75m, null, null)));
        return new Plan(regimen.Id, day, exercise.Id);
    }

    private sealed record Plan(Guid RegimenId, Guid DayId, Guid ExerciseId);
}
