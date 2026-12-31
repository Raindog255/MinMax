using System.Net;

namespace MinMax.Web.Services;

/// <summary>A failed API call with a message that can be shown as is.</summary>
public sealed class ApiException : Exception
{
    public ApiException(string message, HttpStatusCode? status = null, Exception? inner = null)
        : base(message, inner)
    {
        Status = status;
    }

    public HttpStatusCode? Status { get; }

    /// <summary>The server never answered, so nothing was saved.</summary>
    public bool IsOffline => Status is null;
}
