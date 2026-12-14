using Microsoft.Extensions.Configuration;

namespace MinMax.Web.Services;

public sealed class ApiAuthorizationMessageHandler : DelegatingHandler
{
    private readonly string _apiKey;

    public ApiAuthorizationMessageHandler(IConfiguration configuration)
    {
        _apiKey = configuration["Api:Key"] ?? string.Empty;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _apiKey);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
