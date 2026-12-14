namespace MinMax.Application.Contracts;

public sealed record UserDto(
    Guid Id,
    string DisplayName,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastSeenAt);

public sealed record InviteDto(
    Guid Id,
    string Code,
    string RedeemPath,
    bool CreatedByApiKey,
    Guid? CreatedByUserId,
    string? CreatedByDisplayName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? RedeemedAt,
    Guid? RedeemedByUserId,
    string? RedeemedByDisplayName,
    string? Note);

public sealed record CreateInviteRequest(
    int? ExpiresInDays,
    string? Note);

public sealed record RedeemInviteRequest(
    string Code,
    string DisplayName);

public sealed record RedeemInviteResponse(
    UserDto User,
    string AccessToken,
    string TokenType);

public sealed record MeDto(
    string Kind,
    Guid? UserId,
    string DisplayName);
