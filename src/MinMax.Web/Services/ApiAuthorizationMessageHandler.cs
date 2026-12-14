namespace MinMax.Web.Services;

public sealed class ApiAuthorizationMessageHandler : DelegatingHandler
{
    private readonly AuthSession _session;

    public ApiAuthorizationMessageHandler(AuthSession session)
    {
        _session = session;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_session.BearerToken))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _session.BearerToken);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
