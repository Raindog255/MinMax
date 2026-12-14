namespace MinMax.Web.Services;

/// <summary>
/// Bearer used by ApiClient. Defaults to the shared household API key; after invite
/// redeem it can switch to a user access token (also persisted in localStorage).
/// </summary>
public sealed class AuthSession
{
    public const string UserTokenStorageKey = "minmax.userAccessToken";

    public string? BearerToken { get; private set; }

    public bool UsingUserToken { get; private set; }

    public void UseApiKey(string? apiKey)
    {
        BearerToken = apiKey;
        UsingUserToken = false;
    }

    public void UseUserToken(string accessToken)
    {
        BearerToken = accessToken;
        UsingUserToken = true;
    }
}
