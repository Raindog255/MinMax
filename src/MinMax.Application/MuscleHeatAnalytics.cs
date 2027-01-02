namespace MinMax.Application;

/// <summary>
/// Derives muscle-region heat from completed sets (volume × RPE × %1RM × activation × 48h fade).
/// Time is converted to the same scale, so a plank, a bike ride and a squat can share one map.
/// </summary>
public static class MuscleHeatAnalytics
{
    public const decimal BodyweightProxyLbs = 100m;
    public const double HalfLifeHours = 48d;
    public const double LookbackDays = 14d;
    public const double HeatFloor = 0.02d;
    public const decimal DefaultRpeFactor = 0.75m;
    public const decimal DefaultPercentFactor = 1.0m;

    /// <summary>Time under tension that counts as one rep: a 40 s hold scores like a set of 10.</summary>
    public const decimal HoldSecondsPerRep = 4m;

    /// <summary>Cardio is counted lightly: this long at <see cref="ModerateCardioRpe"/> scores like one lifting set.</summary>
    public const decimal CardioSecondsPerSet = 600m;
    public const decimal ModerateCardioRpe = 6m;

    /// <summary>The lifting set cardio is compared to: 10 bodyweight reps at the default effort.</summary>
    public const decimal ReferenceSetStimulus = 10m * BodyweightProxyLbs * DefaultRpeFactor;

    public static decimal Clamp(decimal value, decimal min, decimal max) =>
        value < min ? min : value > max ? max : value;

    public static decimal SetVolume(int? reps, decimal? weight)
    {
        var safeReps = Math.Max(reps ?? 0, 0);
        if (safeReps == 0)
        {
            return 0m;
        }

        var safeWeight = weight is null || weight <= 0 ? BodyweightProxyLbs : weight.Value;
        return safeReps * safeWeight;
    }

    public static decimal RpeFactor(decimal? rpe)
    {
        if (rpe is null)
        {
            return DefaultRpeFactor;
        }

        return Clamp(rpe.Value / 10m, 0.4m, 1.1m);
    }

    public static decimal Percent1RmFactor(decimal? percent1Rm)
    {
        if (percent1Rm is null)
        {
            return DefaultPercentFactor;
        }

        return Clamp(percent1Rm.Value / 100m, 0.4m, 1.15m);
    }

    public static decimal SetStimulus(
        int? reps,
        decimal? weight,
        decimal? rpe,
        decimal? percent1Rm,
        int? durationSeconds = null,
        bool cardio = false)
    {
        if (durationSeconds is not > 0)
        {
            return SetVolume(reps, weight) * RpeFactor(rpe) * Percent1RmFactor(percent1Rm);
        }

        return cardio
            ? CardioStimulus(durationSeconds.Value, rpe)
            : HoldVolume(durationSeconds.Value, weight) * RpeFactor(rpe) * Percent1RmFactor(percent1Rm);
    }

    public static decimal HoldVolume(int seconds, decimal? weight) =>
        seconds / HoldSecondsPerRep * (weight is > 0 ? weight.Value : BodyweightProxyLbs);

    /// <summary>Time × effort, the usual "session RPE" load. Unrated cardio counts as moderate.</summary>
    public static decimal CardioStimulus(int seconds, decimal? rpe) =>
        ReferenceSetStimulus * (seconds / CardioSecondsPerSet) * (Clamp(rpe ?? ModerateCardioRpe, 1m, 10m) / ModerateCardioRpe);

    public static double Decay(double ageHours, double halfLifeHours = HalfLifeHours)
    {
        if (ageHours <= 0)
        {
            return 1d;
        }

        return Math.Pow(0.5d, ageHours / halfLifeHours);
    }

    public static double AgeHours(DateTimeOffset loggedAt, DateTimeOffset asOf) =>
        Math.Max(0d, (asOf - loggedAt).TotalHours);

    public static double ApplyDecay(decimal load, double ageHours, double halfLifeHours = HalfLifeHours) =>
        (double)load * Decay(ageHours, halfLifeHours);

    /// <summary>
    /// The hardest single session any muscle had, before fading. Heat measured against this stays comparable
    /// over time, so the map cools down on rest days instead of always showing something at 100%.
    /// </summary>
    public static double PeakSessionLoad(IEnumerable<(string Muscle, Guid SessionId, decimal Load)> loads) =>
        loads
            .GroupBy(item => (item.Muscle, item.SessionId))
            .Select(group => (double)group.Sum(item => item.Load))
            .DefaultIfEmpty(0d)
            .Max();

    /// <summary>Scale raw heats to 0–1 against <paramref name="reference"/> (empty → all zeros).</summary>
    public static IReadOnlyDictionary<string, double> NormalizeIntensities(
        IReadOnlyDictionary<string, double> rawHeats,
        double? reference = null,
        double floor = HeatFloor)
    {
        var floored = rawHeats.ToDictionary(
            pair => pair.Key,
            pair => pair.Value < floor ? 0d : pair.Value);

        var max = reference ?? floored.Values.DefaultIfEmpty(0d).Max();
        if (max <= 0)
        {
            return floored.ToDictionary(pair => pair.Key, _ => 0d);
        }

        return floored.ToDictionary(
            pair => pair.Key,
            pair => Math.Clamp(pair.Value / max, 0d, 1d));
    }
}
