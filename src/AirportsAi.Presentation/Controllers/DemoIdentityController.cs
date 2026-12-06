using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Responses;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Presentation.Controllers;

/// <summary>
/// Shows the demo users' roles at work. booker-check is protected the way charter booking will
/// be, and goes when booking arrives.
/// </summary>
[ApiController]
[Authorize]
[Route("api/demo")]
[Produces("application/json")]
public sealed class DemoIdentityController : ControllerBase
{
    /// <summary>
    /// Who the token belongs to, and their role.
    /// </summary>
    [HttpGet("me")]
    [ProducesResponseType<DemoMeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public IActionResult Me() => Ok(new DemoMeResponse(
        User.FindFirst("sub")?.Value ?? "",
        User.FindFirst("name")?.Value ?? "",
        User.FindFirst(AuthClaims.Role)?.Value ?? ""));

    /// <summary>
    /// Only bookers may use this, as only bookers will be able to book a charter flight: Alice gets
    /// 200, Bob 403.
    /// </summary>
    [HttpGet("booker-check")]
    [Authorize(Roles = AuthClaims.BookerRole)]
    [ProducesResponseType<BookerCheckResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public IActionResult BookerCheck() =>
        Ok(new BookerCheckResponse($"{User.FindFirst("name")?.Value} is a booker, so may book charter flights."));
}
