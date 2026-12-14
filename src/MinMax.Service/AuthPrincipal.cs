namespace MinMax.Service;

public sealed class AuthPrincipal
{
    public const string HttpContextItemKey = "MinMax.AuthPrincipal";

    public required string Kind { get; init; }

    public Guid? UserId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public bool IsApiKey => string.Equals(Kind, AuthKinds.ApiKey, StringComparison.Ordinal);

    public bool IsUser => string.Equals(Kind, AuthKinds.User, StringComparison.Ordinal);
}

public static class AuthKinds
{
    public const string ApiKey = "api_key";
    public const string User = "user";
}
