using MinMax.Application;
using MinMax.Application.Contracts;

namespace MinMax.Tests;

public sealed class TimedWorkTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 2, 17, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("45", false, 45)]
    [InlineData("30", true, 1800)]
    [InlineData("1:30", false, 90)]
    [InlineData("32:10", true, 1930)]
    [InlineData("1:05:00", true, 3900)]
    [InlineData("90s", true, 90)]
    [InlineData("20m", false, 1200)]
    [InlineData("1h 30m", false, 5400)]
    [InlineData("1,5h", false, 5400)]
    [InlineData("", false, null)]
    public void TryParseDuration_reads_common_forms(string text, bool bareMinutes, int? expected)
    {
        Assert.True(PrescriptionText.TryParseDuration(text, bareMinutes, out var seconds));
        Assert.Equal(expected, seconds);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1:75")]
    [InlineData("25h")]
    [InlineData("a while")]
    public void TryParseDuration_rejects_nonsense(string text) =>
        Assert.False(PrescriptionText.TryParseDuration(text, bareMinutes: false, out _));

    [Theory]
    [InlineData(45, "0:45")]
    [InlineData(1930, "32:10")]
    [InlineData(3900, "1:05:00")]
    public void Duration_round_trips(int seconds, string text)
    {
        Assert.Equal(text, PrescriptionText.Duration(seconds));
        Assert.True(PrescriptionText.TryParseDuration(text, bareMinutes: true, out var parsed));
        Assert.Equal(seconds, parsed);
    }

    [Theory]
    [InlineData("5", "mi", 8046.72)]
    [InlineData("5", "km", 5000)]
    [InlineData("5 km", "mi", 5000)]
    [InlineData("400 m", "mi", 400)]
    [InlineData("3,1", "km", 3100)]
    public void Distance_is_stored_in_meters(string text, string unit, double meters)
    {
        Assert.True(Distance.TryParse(text, unit, out var parsed));
        Assert.Equal((decimal)meters, parsed);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    [InlineData("far")]
    [InlineData("2000 km")]
    public void Distance_rejects_nonsense(string text) =>
        Assert.False(Distance.TryParse(text, "mi", out _));

    [Fact]
    public void Distance_works_out_speed_and_pace()
    {
        Assert.Equal("5.2 mi", Distance.Text(Distance.ToMeters(5.2m, "mi"), "mi"));
        Assert.Equal("15 km/h, 4:00 /km", Distance.SpeedAndPace(5000m, 1200, "km"));
        Assert.Equal(string.Empty, Distance.SpeedAndPace(null, 1200, "km"));
        Assert.Null(Distance.Speed(5000m, null, "km"));
    }

    [Fact]
    public void WorkClock_keeps_counting_until_stopped_and_can_resume()
    {
        var clock = WorkClock.Start(Guid.NewGuid(), Guid.NewGuid(), Now);
        Assert.Equal(0, clock.Elapsed(Now.AddSeconds(0.9)));
        Assert.Equal(300, clock.Elapsed(Now.AddSeconds(300)));

        var stopped = clock.Stop(Now.AddSeconds(50.5));
        Assert.False(stopped.IsRunning);
        Assert.Equal(50, stopped.Elapsed(Now.AddSeconds(500)));
        Assert.Equal(stopped, stopped.Stop(Now.AddSeconds(99)));

        var resumed = stopped.Resume(Now.AddSeconds(100));
        Assert.True(resumed.IsRunning);
        Assert.Equal(61, resumed.Elapsed(Now.AddSeconds(110.5)));
    }

    [Fact]
    public void SetText_goes_by_what_was_logged()
    {
        var hold = Set() with { Weight = 50m, DurationSeconds = 40 };
        var ride = Set() with { DurationSeconds = 1200, DistanceMeters = 5000m, HeartRate = 140 };

        Assert.Equal("50 × 0:40", SetText.Timed(hold, "km"));
        Assert.Equal("20:00 · 5 km", SetText.Timed(ride, "km"));
        Assert.Equal("20:00 · 5 km · 15 km/h, 4:00 /km · 140 bpm", SetText.Timed(ride, "km", full: true));
        Assert.Null(SetText.Timed(Set() with { ExerciseKind = ExerciseKinds.Timed, Reps = 30 }, "km"));
        Assert.Equal("open", SetText.TimedTarget(null, null, "km"));
        Assert.Equal("20:00, 5 km", SetText.TimedTarget(1200, 5000m, "km"));
        Assert.Equal("32 min", SetText.Minutes(1930));
        Assert.Equal("1h 5m", SetText.Minutes(3900));
    }

    [Fact]
    public void Prefill_takes_time_from_the_plan_then_last_time()
    {
        var last = Set() with { Completed = true, DurationSeconds = 55, DistanceMeters = 900m };

        Assert.Equal(45, SetPrefill.Seconds(Set() with { TargetDurationSeconds = 45 }, [last]));
        Assert.Equal(55, SetPrefill.Seconds(Set(), [last]));
        Assert.Equal(900m, SetPrefill.DistanceHint(Set(), [last]));
        Assert.Null(SetPrefill.Seconds(Set(), []));
    }

    [Fact]
    public void Heat_scores_ten_moderate_minutes_like_one_lifting_set()
    {
        var lifting = MuscleHeatAnalytics.SetStimulus(10, null, null, null);

        Assert.Equal(lifting, MuscleHeatAnalytics.SetStimulus(null, null, 6m, null, 600, cardio: true));
        Assert.Equal(lifting, MuscleHeatAnalytics.SetStimulus(null, null, null, null, 600, cardio: true));
        Assert.Equal(lifting * 3m, MuscleHeatAnalytics.SetStimulus(null, null, 9m, null, 1200, cardio: true));
    }

    [Fact]
    public void Heat_scores_a_40_second_hold_like_ten_reps()
    {
        Assert.Equal(
            MuscleHeatAnalytics.SetStimulus(10, 50m, 8m, null),
            MuscleHeatAnalytics.SetStimulus(null, 50m, 8m, null, 40));
        Assert.Equal(
            MuscleHeatAnalytics.SetStimulus(10, null, null, null),
            MuscleHeatAnalytics.SetStimulus(null, null, null, null, 40));
    }

    [Fact]
    public void AggregateTimedSession_only_counts_time_that_has_a_distance_toward_speed()
    {
        var total = ProgressAnalytics.AggregateTimedSession([(600, 2000m, 140), (300, null, null), (null, null, null)]);

        Assert.Equal(600, total.LongestSeconds);
        Assert.Equal(900, total.TotalSeconds);
        Assert.Equal(2000m, total.DistanceMeters);
        Assert.Equal(600, total.SecondsWithDistance);
        Assert.Equal(140, total.AvgHeartRate);
    }

    private static SessionSetDto Set() => RunnerLogicTests.Set(1);
}
