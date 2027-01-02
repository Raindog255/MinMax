namespace MinMax.Application;

/// <summary>
/// Counts up while a timed or cardio set is being done. Like <see cref="RestClock"/> it goes by the clock, so it
/// survives a refresh and a phone that slept. It has no end: a target only triggers the cue.
/// </summary>
/// <param name="StartedAt">When the current stretch began.</param>
/// <param name="StoppedAt">When it was stopped, or null while running.</param>
/// <param name="BankedSeconds">Time from earlier stretches, if it was stopped and resumed.</param>
public sealed record WorkClock(
    Guid SessionId,
    Guid SetId,
    DateTimeOffset StartedAt,
    DateTimeOffset? StoppedAt = null,
    double BankedSeconds = 0)
{
    public static WorkClock Start(Guid sessionId, Guid setId, DateTimeOffset now) => new(sessionId, setId, now);

    public bool IsRunning => StoppedAt is null;

    /// <summary>Whole seconds done, rounded down so the display never runs ahead.</summary>
    public int Elapsed(DateTimeOffset now) => Math.Min((int)Total(now), PrescriptionText.MaxDurationSeconds);

    public WorkClock Stop(DateTimeOffset now) => IsRunning ? this with { StoppedAt = now } : this;

    public WorkClock Resume(DateTimeOffset now) =>
        IsRunning ? this : this with { BankedSeconds = Total(now), StartedAt = now, StoppedAt = null };

    private double Total(DateTimeOffset now) => BankedSeconds + Math.Max(0, ((StoppedAt ?? now) - StartedAt).TotalSeconds);
}
