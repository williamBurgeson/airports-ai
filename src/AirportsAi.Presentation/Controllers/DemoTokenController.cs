using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Requests;
using AirportsAi.Presentation.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Presentation.Controllers;

[ApiController]
[Route("api/demo/token")]
[Produces("application/json")]
[AllowAnonymous]
public sealed class DemoTokenController(DemoTokenIssuer issuer) : ControllerBase
{
    /// <summary>
    /// Sign in as a demo user, without a password, and get a token for the other endpoints.
    /// "alice" is a booker and "bob" a viewer; both can read everything. This stands in for a real
    /// identity provider and authenticates nobody.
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

        var (token, expiresAt) = issuer.Issue(user);
        return Ok(new DemoTokenResponse(token, "Bearer", expiresAt, user.Id, user.Role));
    }
}
