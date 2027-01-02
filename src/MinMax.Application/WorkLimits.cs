namespace MinMax.Application;

public static class WorkLimits
{
    public const int MinHeartRate = 30;
    public const int MaxHeartRate = 250;

    /// <summary>What's wrong with a time, distance or heart rate, or null if they're fine. Blank is always fine.</summary>
    public static string? Problem(int? seconds, decimal? meters, int? heartRate = null)
    {
        if (seconds is < 1 or > PrescriptionText.MaxDurationSeconds)
        {
            return "Time must be between 1 second and 24 hours.";
        }

        if (meters is <= 0 or > Distance.MaxMeters)
        {
            return "Distance must be more than 0 and at most 1,000 km.";
        }

        return heartRate is < MinHeartRate or > MaxHeartRate
            ? $"Heart rate must be between {MinHeartRate} and {MaxHeartRate}."
            : null;
    }
}
