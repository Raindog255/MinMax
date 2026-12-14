namespace MinMax.Infrastructure.Entities;

public sealed class User
{
    public Guid Id { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    /// <summary>SHA-256 hex of the bearer access token returned at redeem time.</summary>
    public string AccessTokenHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? LastSeenAt { get; set; }

    public ICollection<Invite> CreatedInvites { get; set; } = new List<Invite>();

    public ICollection<Invite> RedeemedInvites { get; set; } = new List<Invite>();
}
