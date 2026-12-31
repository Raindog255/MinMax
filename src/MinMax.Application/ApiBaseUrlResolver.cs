namespace MinMax.Application;

/// <summary>
/// Resolves the API base URL for desktop vs phone (LAN/Tailscale) browsing.
/// </summary>
public static class ApiBaseUrlResolver
{
    public static string Resolve(string configured, string pageBaseAddress)
    {
        if (!Uri.TryCreate(configured, UriKind.Absolute, out var apiUri))
        {
            return configured;
        }

        if (!Uri.TryCreate(pageBaseAddress, UriKind.Absolute, out var pageUri))
        {
            return EnsureTrailingSlash(apiUri.ToString());
        }

        if (IsLoopbackHost(apiUri.Host) && !IsLoopbackHost(pageUri.Host))
        {
            // Keep the configured port and swap the host to the phone-reachable address. An HTTPS page
            // has to call an HTTPS API, because browsers block plain HTTP calls from it.
            var rewritten = new UriBuilder(apiUri)
            {
                Host = pageUri.Host,
                Scheme = pageUri.Scheme == Uri.UriSchemeHttps ? Uri.UriSchemeHttps : apiUri.Scheme,
                Port = apiUri.Port
            };
            return EnsureTrailingSlash(rewritten.Uri.ToString());
        }

        return EnsureTrailingSlash(apiUri.ToString());
    }

    public static bool IsLoopbackHost(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || host is "127.0.0.1" or "::1" or "[::1]";

    static string EnsureTrailingSlash(string url) =>
        url.EndsWith('/') ? url : url + "/";
}
