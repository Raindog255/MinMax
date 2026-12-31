using MinMax.Application;

namespace MinMax.Tests;

public sealed class MuscleHeatAnalyticsTests
{
    [Fact]
    public void SetVolume_uses_bodyweight_proxy_when_weight_missing() =>
        Assert.Equal(8m * MuscleHeatAnalytics.BodyweightProxyLbs, MuscleHeatAnalytics.SetVolume(8, null));

    [Fact]
    public void SetVolume_uses_bodyweight_proxy_when_weight_zero() =>
        Assert.Equal(6m * MuscleHeatAnalytics.BodyweightProxyLbs, MuscleHeatAnalytics.SetVolume(6, 0m));

    [Fact]
    public void SetVolume_multiplies_reps_and_weight() =>
        Assert.Equal(675m, MuscleHeatAnalytics.SetVolume(5, 135m));

    [Fact]
    public void RpeFactor_defaults_when_missing() =>
        Assert.Equal(MuscleHeatAnalytics.DefaultRpeFactor, MuscleHeatAnalytics.RpeFactor(null));

    [Fact]
    public void RpeFactor_clamps_high_and_low()
    {
        Assert.Equal(0.4m, MuscleHeatAnalytics.RpeFactor(1m));
        Assert.Equal(1.1m, MuscleHeatAnalytics.RpeFactor(12m));
        Assert.Equal(0.8m, MuscleHeatAnalytics.RpeFactor(8m));
    }

    [Fact]
    public void Percent1RmFactor_defaults_when_missing() =>
        Assert.Equal(MuscleHeatAnalytics.DefaultPercentFactor, MuscleHeatAnalytics.Percent1RmFactor(null));

    [Fact]
    public void Percent1RmFactor_clamps()
    {
        Assert.Equal(0.4m, MuscleHeatAnalytics.Percent1RmFactor(10m));
        Assert.Equal(1.15m, MuscleHeatAnalytics.Percent1RmFactor(150m));
        Assert.Equal(0.75m, MuscleHeatAnalytics.Percent1RmFactor(75m));
    }

    [Fact]
    public void SetStimulus_combines_volume_rpe_and_percent()
    {
        // 5*135 * 0.8 * 0.75 = 405
        Assert.Equal(405m, MuscleHeatAnalytics.SetStimulus(5, 135m, 8m, 75m));
    }

    [Fact]
    public void Decay_is_one_at_age_zero() =>
        Assert.Equal(1d, MuscleHeatAnalytics.Decay(0));

    [Fact]
    public void Decay_is_half_at_half_life() =>
        Assert.Equal(0.5d, MuscleHeatAnalytics.Decay(MuscleHeatAnalytics.HalfLifeHours), 6);

    [Fact]
    public void Decay_is_quarter_at_two_half_lives() =>
        Assert.Equal(0.25d, MuscleHeatAnalytics.Decay(MuscleHeatAnalytics.HalfLifeHours * 2), 6);

    [Fact]
    public void NormalizeIntensities_floors_and_scales_to_max()
    {
        var raw = new Dictionary<string, double>
        {
            ["chest"] = 100d,
            ["triceps"] = 50d,
            ["biceps"] = 0.01d
        };

        var intensities = MuscleHeatAnalytics.NormalizeIntensities(raw);
        Assert.Equal(1d, intensities["chest"]);
        Assert.Equal(0.5d, intensities["triceps"]);
        Assert.Equal(0d, intensities["biceps"]);
    }

    [Fact]
    public void NormalizeIntensities_all_zero_when_empty_heat()
    {
        var intensities = MuscleHeatAnalytics.NormalizeIntensities(
            new Dictionary<string, double> { ["chest"] = 0.01d });
        Assert.Equal(0d, intensities["chest"]);
    }

    [Fact]
    public void NormalizeIntensities_with_peak_session_reference_cools_down_over_time()
    {
        var monday = Guid.NewGuid();
        var wednesday = Guid.NewGuid();
        var peak = MuscleHeatAnalytics.PeakSessionLoad(
        [
            ("quads", monday, 600m),
            ("quads", monday, 400m),
            ("chest", wednesday, 500m)
        ]);
        Assert.Equal(1000d, peak);

        double QuadsAfter(double hours) => MuscleHeatAnalytics.NormalizeIntensities(
            new Dictionary<string, double> { ["quads"] = MuscleHeatAnalytics.ApplyDecay(1000m, hours) }, peak)["quads"];

        Assert.Equal(1d, QuadsAfter(0), 3);
        Assert.Equal(0.5d, QuadsAfter(48), 3);
        Assert.True(QuadsAfter(24 * 7) < 0.1);
    }
}
