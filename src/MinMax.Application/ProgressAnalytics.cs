namespace MinMax.Application;

public static class ProgressAnalytics
{
    /// <summary>Volume for one logged set: reps × weight (lbs). Zero when either side is missing/non-positive.</summary>
    public static decimal SetVolume(int? reps, decimal? weight)
    {
        if (reps is null or <= 0 || weight is null || weight <= 0)
        {
            return 0m;
        }

        return reps.Value * weight.Value;
    }

    /// <summary>Totals for timed and cardio sets. Heart rate is weighted by time, so a long set counts for more.</summary>
    public static TimedSessionAggregate AggregateTimedSession(
        IEnumerable<(int? Seconds, decimal? Meters, int? HeartRate)> completedSets)
    {
        var timed = completedSets.Where(set => set.Seconds is > 0).ToList();
        var measured = timed.Where(set => set.Meters is > 0).ToList();
        var beats = timed.Where(set => set.HeartRate is > 0).ToList();
        return new TimedSessionAggregate(
            LongestSeconds: timed.Max(set => set.Seconds),
            TotalSeconds: timed.Sum(set => set.Seconds!.Value),
            DistanceMeters: measured.Sum(set => set.Meters!.Value),
            SecondsWithDistance: measured.Sum(set => set.Seconds!.Value),
            AvgHeartRate: beats.Count == 0
                ? null
                : (int)Math.Round(beats.Sum(set => (double)set.HeartRate!.Value * set.Seconds!.Value) / beats.Sum(set => set.Seconds!.Value)));
    }

    public static ExerciseSessionAggregate AggregateExerciseSession(
        IEnumerable<(int? Reps, decimal? Weight)> completedSets)
    {
        decimal volume = 0m;
        decimal weightSum = 0m;
        int weightCount = 0;
        decimal? maxWeight = null;
        var totalReps = 0;
        var completedSetsCount = 0;

        foreach (var (reps, weight) in completedSets)
        {
            completedSetsCount++;
            if (reps is > 0)
            {
                totalReps += reps.Value;
            }

            if (weight is > 0)
            {
                weightSum += weight.Value;
                weightCount++;
                if (maxWeight is null || weight.Value > maxWeight.Value)
                {
                    maxWeight = weight.Value;
                }
            }

            volume += SetVolume(reps, weight);
        }

        return new ExerciseSessionAggregate(
            MaxWeight: maxWeight,
            AvgWeight: weightCount == 0 ? null : decimal.Round(weightSum / weightCount, 2),
            TotalReps: totalReps,
            CompletedSets: completedSetsCount,
            Volume: decimal.Round(volume, 2));
    }
}

/// <param name="SecondsWithDistance">Time in the sets that have a distance, for working out speed.</param>
public sealed record TimedSessionAggregate(
    int? LongestSeconds,
    int TotalSeconds,
    decimal DistanceMeters,
    int SecondsWithDistance,
    int? AvgHeartRate);

public sealed record ExerciseSessionAggregate(
    decimal? MaxWeight,
    decimal? AvgWeight,
    int TotalReps,
    int CompletedSets,
    decimal Volume);
