namespace MinMax.Application;

/// <summary>Derives muscle-region heat from completed sets (volume × RPE × %1RM × activation × 48h fade).</summary>
public static class MuscleHeatAnalytics
{
    public const decimal BodyweightProxyLbs = 100m;
    public const double HalfLifeHours = 48d;
    public const double LookbackDays = 14d;
    public const double HeatFloor = 0.02d;
    public const decimal DefaultRpeFactor = 0.75m;
    public const decimal DefaultPercentFactor = 1.0m;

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

    public static decimal SetStimulus(int? reps, decimal? weight, decimal? rpe, decimal? percent1Rm) =>
        SetVolume(reps, weight) * RpeFactor(rpe) * Percent1RmFactor(percent1Rm);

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

    /// <summary>Normalize raw heats to 0–1 using the max heat in the snapshot (empty → all zeros).</summary>
    public static IReadOnlyDictionary<string, double> NormalizeIntensities(
        IReadOnlyDictionary<string, double> rawHeats,
        double floor = HeatFloor)
    {
        var floored = rawHeats.ToDictionary(
            pair => pair.Key,
            pair => pair.Value < floor ? 0d : pair.Value);

        var max = floored.Values.DefaultIfEmpty(0d).Max();
        if (max <= 0)
        {
            return floored.ToDictionary(pair => pair.Key, _ => 0d);
        }

        return floored.ToDictionary(
            pair => pair.Key,
            pair => Math.Clamp(pair.Value / max, 0d, 1d));
    }
}
