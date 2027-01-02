using MinMax.Application;
using MinMax.Application.Contracts;

namespace MinMax.Tests;

public sealed class RunnerLogicTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RestClock_counts_down_by_the_clock_and_reports_overrun()
    {
        var clock = RestClock.Start(Guid.NewGuid(), Now, 90);

        Assert.Equal(90, clock.Remaining(Now));
        Assert.Equal(1, clock.Remaining(Now.AddSeconds(89.5)));
        Assert.True(clock.IsRunning(Now.AddSeconds(89.9)));
        Assert.False(clock.IsRunning(Now.AddSeconds(90)));
        Assert.Equal(12, clock.OverrunSeconds(Now.AddSeconds(102)));
        Assert.Equal(90, clock.TakenSeconds(Now.AddSeconds(140)));
    }

    [Fact]
    public void RestClock_records_rest_taken_when_skipped()
    {
        var clock = RestClock.Start(Guid.NewGuid(), Now, 90) with { SkippedAt = Now.AddSeconds(40) };

        Assert.False(clock.IsRunning(Now.AddSeconds(41)));
        Assert.Equal(40, clock.TakenSeconds(Now.AddSeconds(75)));
        Assert.Equal(0, clock.OverrunSeconds(Now.AddSeconds(200)));
    }

    [Fact]
    public void RestClock_adjust_never_ends_in_the_past()
    {
        var clock = RestClock.Start(Guid.NewGuid(), Now, 90);

        Assert.Equal(105, clock.Adjust(15, Now).Remaining(Now));
        Assert.Equal(0, clock.Adjust(-15, Now.AddSeconds(80)).Remaining(Now.AddSeconds(80)));
    }

    [Fact]
    public void NextDay_follows_the_last_completed_day_and_wraps()
    {
        var regimen = Regimen("Push", "Pull", "Rest", "Legs");

        Assert.Equal("Push", TrainingPlan.NextDay([regimen], [])!.Name);
        Assert.Equal("Pull", TrainingPlan.NextDay([regimen], [Session(regimen, 0, 1)])!.Name);
        Assert.Equal("Legs", TrainingPlan.NextDay([regimen], [Session(regimen, 0, 4), Session(regimen, 1, 2)])!.Name);
        Assert.Equal("Push", TrainingPlan.NextDay([regimen], [Session(regimen, 3, 1)])!.Name);
    }

    [Fact]
    public void NextDay_ignores_abandoned_sessions_and_deleted_days()
    {
        var regimen = Regimen("Push", "Pull");
        var orphan = Session(regimen, 0, 0) with { RegimenDayId = Guid.NewGuid() };

        Assert.Equal(
            "Pull",
            TrainingPlan.NextDay(
                [regimen],
                [orphan, Session(regimen, 1, 1) with { Status = "abandoned" }, Session(regimen, 0, 2)])!.Name);
        Assert.Null(TrainingPlan.NextDay([], [orphan]));
    }

    [Fact]
    public void Prefill_carries_todays_weight_forward()
    {
        var first = Set(1, target: 135m) with { Completed = true, Weight = 140m };
        var second = Set(2, target: 135m);

        Assert.Equal(135m, SetPrefill.Weight(first, [first, second], []));
        Assert.Equal(140m, SetPrefill.Weight(second, [first, second], []));
        Assert.Equal(77.8m, SetPrefill.PlannedPercent1Rm(second with { TargetPercent1Rm = 75m }, 140m));
    }

    [Fact]
    public void Prefill_uses_last_time_when_the_plan_has_no_target()
    {
        var last = new[] { Set(1) with { Completed = true, Weight = 25m, Reps = 9 } };
        var today = Set(2);

        Assert.Equal(25m, SetPrefill.Weight(today, [today], last));
        Assert.Equal(9, SetPrefill.Reps(today, last));
        Assert.Null(SetPrefill.PlannedPercent1Rm(today, 25m));
    }

    private static RegimenDetailDto Regimen(params string[] days)
    {
        var id = Guid.NewGuid();
        return new RegimenDetailDto(id, "Plan", null, true, Now, Now, days.Select((name, index) =>
        {
            var dayId = Guid.NewGuid();
            RegimenExerciseDto[] exercises = name == "Rest"
                ? []
                : [new RegimenExerciseDto(Guid.NewGuid(), dayId, Guid.NewGuid(), "Lift", 0, 3, 8, null, null, null, null, null, null, null)];
            return new RegimenDayDto(dayId, id, index, name, null, exercises);
        }).ToList());
    }

    private static SessionSummaryDto Session(RegimenDetailDto regimen, int day, int daysAgo) =>
        new(Guid.NewGuid(), regimen.Days[day].Id, null, regimen.Id, null, null, Now.AddDays(-daysAgo), null, "completed", 3, 3);

    internal static SessionSetDto Set(int index, decimal? target = null) =>
        new(Guid.NewGuid(), Guid.Empty, Guid.Empty, "Lift", null, index, null, null, null, null, false, false, null,
            null, null, null, null, target, null, null, Now);
}
