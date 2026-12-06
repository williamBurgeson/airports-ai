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
    [EndpointSummary("Ask a question about airports in plain English")]
    [EndpointDescription(
        "An AI model answers using the MCP tools, acting as you, and the response holds its answer and the " +
        "data from each tool it called. This runs on a small free daily allowance of AI calls shared by " +
        "everyone, so please ask a few questions rather than many. Each address may ask a few a minute and a " +
        "few dozen a day (429 past either); once the day's allowance is used up, or if the free model is busy, the answer is 503.")]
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
