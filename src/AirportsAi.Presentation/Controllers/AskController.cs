using AirportsAi.Application.Ai;
using AirportsAi.Presentation.Ask;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;

namespace AirportsAi.Presentation.Controllers;

[ApiController]
[Authorize]
[Route("api/ask")]
[Produces("application/json")]
public sealed class AskController(AiHost host) : ControllerBase
{
    /// <summary>
    /// Ask a question about airports in plain English. An AI model answers it using the MCP tools,
    /// acting as you. The response holds the answer and the data from each tool it called.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting(AskOptions.RateLimitPolicy)]
    [ProducesResponseType<AskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Ask(AskRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await host.AskAsync(request, Request.Headers[HeaderNames.Authorization], cancellationToken));
        }
        catch (AiUnavailableException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable, title: "The AI is unavailable");
        }
    }
}
