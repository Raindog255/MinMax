namespace MinMax.Infrastructure.Entities;

public sealed class Session
{
    public Guid Id { get; set; }

    public Guid? RegimenDayId { get; set; }

    public RegimenDay? RegimenDay { get; set; }

    /// <summary>Owning user when started with a redeemed invite token; null for shared API-key sessions.</summary>
    public Guid? CreatedByUserId { get; set; }

    public User? CreatedByUser { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public string Status { get; set; } = SessionStatus.InProgress;

    public string? Notes { get; set; }

    public ICollection<SessionSet> Sets { get; set; } = new List<SessionSet>();
}

public static class SessionStatus
{
    public const string InProgress = "in_progress";
    public const string Completed = "completed";
    public const string Abandoned = "abandoned";
}
