using MinMax.Application.Contracts;

namespace MinMax.Application;

/// <summary>How timed and cardio sets read in the runner, the plan and history.</summary>
public static class SetText
{
    /// <summary>
    /// "0:45", "50 × 0:40" or "20:00 · 5.2 mi". Goes by what was logged rather than the exercise's current type, so old
    /// sets still read right after the type changes. Null for a set logged in reps.
    /// </summary>
    public static string? Timed(SessionSetDto set, string distanceUnit, bool full = false)
    {
        if (set.DurationSeconds is not int seconds)
        {
            return null;
        }

        var weight = set.Weight is > 0 ? $"{PrescriptionText.Number(set.Weight)} × " : string.Empty;
        string[] parts =
        [
            weight + PrescriptionText.Duration(seconds),
            Distance.Text(set.DistanceMeters, distanceUnit),
            full ? Distance.SpeedAndPace(set.DistanceMeters, seconds, distanceUnit) : string.Empty,
            full && set.HeartRate is int beats ? $"{beats} bpm" : string.Empty
        ];
        return string.Join(" · ", parts.Where(part => part.Length > 0));
    }

    /// <summary>The time or distance asked for: "20:00", "5 mi", "20:00, 5 mi", or "open".</summary>
    public static string TimedTarget(int? seconds, decimal? meters, string distanceUnit)
    {
        var text = string.Join(", ", new[] { PrescriptionText.Duration(seconds), Distance.Text(meters, distanceUnit) }.Where(part => part.Length > 0));
        return text.Length > 0 ? text : "open";
    }

    /// <summary>Whole minutes for totals: "32 min", or "1h 5m" past the hour.</summary>
    public static string Minutes(int seconds)
    {
        var minutes = Math.Max(1, (int)Math.Round(seconds / 60d));
        return minutes >= 60 ? $"{minutes / 60}h {minutes % 60}m" : $"{minutes} min";
    }
}
