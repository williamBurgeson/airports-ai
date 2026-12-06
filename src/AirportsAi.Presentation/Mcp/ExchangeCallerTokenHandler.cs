using System.Net.Http.Headers;
using AirportsAi.Presentation.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// Gives each REST API call from the MCP tools a token for the API, made by exchanging the MCP
/// caller's token: the same user and role, with the MCP server recorded as acting for them. The
/// caller's own token, issued for the MCP server, is never passed on. If the exchange is refused,
/// the call goes without a token and the API answers 401.
/// </summary>
public sealed class ExchangeCallerTokenHandler(
    IHttpContextAccessor httpContextAccessor,
    ITokenExchange tokenExchange,
    IOptions<DemoAuthOptions> options) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var authorization = httpContextAccessor.HttpContext?.Request.Headers[HeaderNames.Authorization].ToString();

        if (AuthenticationHeaderValue.TryParse(authorization, out var header) &&
            string.Equals(header.Scheme, "Bearer", StringComparison.OrdinalIgnoreCase) &&
            header.Parameter is { } callerToken)
        {
            try
            {
                var apiToken = await tokenExchange.ExchangeAsync(
                    callerToken, options.Value.McpAudience, options.Value.Audience, TokenActors.McpServer, cancellationToken);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiToken);
            }
            catch (TokenExchangeException)
            {
                // No token on the call: the API refuses it, and the tool reports that.
            }
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
