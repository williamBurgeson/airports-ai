using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using AirportsAi.Application.Ai;
using AirportsAi.Contracts.Ask;
using AirportsAi.Presentation.Ask;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;
using Microsoft.Net.Http.Headers;

namespace AirportsAi.Presentation.Controllers;

[ApiController]
[Authorize]
[Route("api/ask")]
public sealed class AskController(AiHost host, ILogger<AskController> logger) : ControllerBase
{
    private const string AiUnavailableTitle = "The AI is unavailable";

    private const string AllowanceNote =
        "This runs on a small free daily allowance of AI calls shared by everyone, so please ask a few questions " +
        "rather than many. Each address may ask a few a minute and a few dozen a day (429 past either).";

    /// <summary>
    /// Ask a question about airports in plain English. An AI model answers it using the MCP tools,
    /// acting as you. The response holds the answer and the data from each tool it called.
    /// </summary>
    [HttpPost]
    [Produces("application/json")]
    [EndpointSummary("Ask a question about airports in plain English")]
    [EndpointDescription(
        "An AI model answers using the MCP tools, acting as you, and the response holds its answer, in light " +
        "Markdown (bold, italics and short lists), and the data from each tool it called. " + AllowanceNote + " Once the day's allowance is used up, or if the " +
        "free model is busy, the answer is 503.")]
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
            return Ok(await host.AskAsync(request, Authorization, progress: null, cancellationToken));
        }
        catch (AiUnavailableException ex)
        {
            return Problem(detail: ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable, title: AiUnavailableTitle);
        }
    }

    /// <summary>
    /// Ask a question, and watch it being answered: each call to the model, each retry, each tool
    /// call and result, then the answer, as server-sent events.
    /// </summary>
    [HttpPost("stream")]
    [Produces("text/event-stream")]
    [EndpointSummary("Ask a question and watch it being answered, as server-sent events")]
    [EndpointDescription(
        "The same question as POST /api/ask, answered as a stream of events as they happen: askingModel, " +
        "retryingModel, callingTool and toolResult, then either answer (the same data as POST /api/ask) or failed " +
        "(why the AI could not answer). Waits longer than POST /api/ask, since each step can be seen. " + AllowanceNote)]
    [EnableRateLimiting(AskOptions.RateLimitPolicy)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public IResult AskStream(AskRequest request, CancellationToken cancellationToken)
    {
        // The AI model's client is shared by every request; it finds this request's progress here.
        var progress = new AskProgress();
        HttpContext.Features.Set(progress);

        return TypedResults.ServerSentEvents(StreamAsync(request, Authorization, progress, cancellationToken));
    }

    private string? Authorization => Request.Headers[HeaderNames.Authorization];

    // Answers in the background while the progress events stream out, and ends with the answer or
    // the reason there is none. The status was sent with the first event, so a failure arrives as a
    // failed event rather than a status code.
    private async IAsyncEnumerable<SseItem<object>> StreamAsync(
        AskRequest request,
        string? authorization,
        AskProgress progress,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var answering = AnswerAsync(request, authorization, progress, cancellationToken);

        await foreach (var item in progress.ReadAllAsync(cancellationToken))
        {
            yield return item;
        }

        await answering;
    }

    private async Task AnswerAsync(AskRequest request, string? authorization, AskProgress progress, CancellationToken cancellationToken)
    {
        try
        {
            progress.Answer(await host.AskAsync(request, authorization, progress, cancellationToken));
        }
        catch (AiUnavailableException ex)
        {
            progress.Failed(new ProblemDetails
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = AiUnavailableTitle,
                Detail = ex.Message,
            });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The asker went away; there is no one to tell.
            progress.Stop();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "A streamed question failed.");
            progress.Failed(new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "The question could not be answered",
            });
        }
    }
}
