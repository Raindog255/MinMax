namespace MinMax.Application;

/// <summary>
/// A rest period measured against the clock rather than counted in ticks, so it survives a page
/// refresh and stays right when the browser slows timers in a background tab.
/// </summary>
public sealed record RestClock(
    Guid SessionId,
    DateTimeOffset StartedAt,
    DateTimeOffset EndsAt,
    DateTimeOffset? SkippedAt = null)
{
    public static RestClock Start(Guid sessionId, DateTimeOffset now, int seconds) =>
        new(sessionId, now, now.AddSeconds(seconds));

    public bool IsRunning(DateTimeOffset now) => SkippedAt is null && now < EndsAt;

    /// <summary>Whole seconds left, rounded up so the display reaches 0:00 exactly when rest ends.</summary>
    public int Remaining(DateTimeOffset now) =>
        IsRunning(now) ? (int)Math.Ceiling((EndsAt - now).TotalSeconds) : 0;

    public double FractionLeft(DateTimeOffset now)
    {
        var total = (EndsAt - StartedAt).TotalSeconds;
        return total <= 0 ? 0 : Math.Clamp((EndsAt - now).TotalSeconds / total, 0, 1);
    }

    public int OverrunSeconds(DateTimeOffset now) =>
        SkippedAt is null && now > EndsAt ? (int)(now - EndsAt).TotalSeconds : 0;

    public RestClock Adjust(int seconds, DateTimeOffset now)
    {
        var end = EndsAt.AddSeconds(seconds);
        return this with { EndsAt = end < now ? now : end };
    }

    /// <summary>
    /// Rest actually taken. Capped at the planned length, because time after the timer ends
    /// is partly the next set itself.
    /// </summary>
    public int TakenSeconds(DateTimeOffset now)
    {
        var stop = SkippedAt ?? now;
        return Math.Max(0, (int)Math.Round(((stop < EndsAt ? stop : EndsAt) - StartedAt).TotalSeconds));
    }
}
