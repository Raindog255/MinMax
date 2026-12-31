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
            await intruder.PostAsync($"/sessions/{session.Id}/abandon", null)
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
        return new Plan(day, exercise.Id);
    }

    private sealed record Plan(Guid DayId, Guid ExerciseId);
}
