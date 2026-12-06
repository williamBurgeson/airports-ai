using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// Sends the MCP caller's bearer token with each REST API call, so the API applies its usual
/// checks to whoever is behind the AI. This is plain passthrough; in a production system the MCP
/// server would exchange the token for one issued for the API instead.
/// </summary>
public sealed class ForwardCallerTokenHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authorization = httpContextAccessor.HttpContext?.Request.Headers[HeaderNames.Authorization].ToString();
        if (!string.IsNullOrEmpty(authorization))
        {
            request.Headers.TryAddWithoutValidation(HeaderNames.Authorization, authorization);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
