namespace MinMax.Infrastructure.Entities;

public sealed class Invite
{
    public Guid Id { get; set; }

    /// <summary>Opaque redeem code (shown in invite link).</summary>
    public string Code { get; set; } = string.Empty;

    public Guid? CreatedByUserId { get; set; }

    public User? CreatedByUser { get; set; }

    /// <summary>True when created with the shared household API key (Luke local admin).</summary>
    public bool CreatedByApiKey { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset? RedeemedAt { get; set; }

    public Guid? RedeemedByUserId { get; set; }

    public User? RedeemedByUser { get; set; }

    public string? Note { get; set; }
}
