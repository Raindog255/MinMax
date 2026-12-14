using MinMax.Application;

namespace MinMax.Tests;

public sealed class ProgressAnalyticsTests
{
    [Fact]
    public void SetVolume_returns_zero_when_reps_missing() =>
        Assert.Equal(0m, ProgressAnalytics.SetVolume(null, 135m));

    [Fact]
    public void SetVolume_returns_zero_when_weight_missing() =>
        Assert.Equal(0m, ProgressAnalytics.SetVolume(5, null));

    [Fact]
    public void SetVolume_returns_zero_when_reps_non_positive() =>
        Assert.Equal(0m, ProgressAnalytics.SetVolume(0, 135m));

    [Fact]
    public void SetVolume_returns_zero_when_weight_non_positive() =>
        Assert.Equal(0m, ProgressAnalytics.SetVolume(5, 0m));

    [Fact]
    public void SetVolume_multiplies_reps_and_weight() =>
        Assert.Equal(675m, ProgressAnalytics.SetVolume(5, 135m));

    [Fact]
    public void AggregateExerciseSession_tracks_max_avg_reps_and_volume()
    {
        var agg = ProgressAnalytics.AggregateExerciseSession(
        [
            (5, 135m),
            (5, 145m),
            (3, 155m)
        ]);

        Assert.Equal(155m, agg.MaxWeight);
        Assert.Equal(145m, agg.AvgWeight);
        Assert.Equal(13, agg.TotalReps);
        Assert.Equal(3, agg.CompletedSets);
        Assert.Equal(5 * 135m + 5 * 145m + 3 * 155m, agg.Volume);
    }
}
