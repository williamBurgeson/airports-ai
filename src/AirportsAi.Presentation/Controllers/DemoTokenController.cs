using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Requests;
using AirportsAi.Presentation.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AirportsAi.Presentation.Controllers;

[ApiController]
[Route("api/demo/token")]
[Produces("application/json")]
[AllowAnonymous]
public sealed class DemoTokenController(DemoTokenIssuer issuer, IOptions<DemoAuthOptions> options) : ControllerBase
{
    /// <summary>
    /// Sign in as a demo user, without a password, and get a token for the other endpoints.
    /// "alice" is a booker and "bob" a viewer; both can read everything. This stands in for a real
    /// identity provider and authenticates nobody. Ask for audience "mcp" to get a token for the MCP
    /// server; the default, "api", is for the REST API and /api/ask.
    /// </summary>
    [HttpPost]
    [ProducesResponseType<DemoTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public IActionResult Issue(DemoTokenRequest request)
    {
        if (DemoUsers.Find(request.User ?? "") is not { } user)
        {
            ModelState.AddModelError(
                "user",
                $"'{request.User}' is not a demo user. Users: {string.Join(", ", DemoUsers.All.Select(u => u.Id))}.");
            return ValidationProblem(ModelState);
        }

        var audience = (request.Audience ?? "api").Trim().ToLowerInvariant() switch
        {
            "api" => options.Value.Audience,
            "mcp" => options.Value.McpAudience,
            _ => null,
        };

        if (audience is null)
        {
            ModelState.AddModelError("audience", $"'{request.Audience}' is not an audience. Audiences: api, mcp.");
            return ValidationProblem(ModelState);
        }

        var (token, expiresAt) = issuer.Issue(user, audience);
        return Ok(new DemoTokenResponse(token, "Bearer", expiresAt, user.Id, user.Role, audience));
    }
}
