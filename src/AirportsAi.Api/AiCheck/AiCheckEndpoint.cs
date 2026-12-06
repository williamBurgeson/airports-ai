using AirportsAi.Api.RateLimiting;
using AirportsAi.Application.Ai;
using Microsoft.Extensions.AI;

namespace AirportsAi.Api.AiCheck;

/// <summary>
/// Checks that the key, the model and the route to the provider all work. The prompt is fixed, so
/// the endpoint cannot be used as a general chatbot.
/// </summary>
public static class AiCheckEndpoint
{
    public static IEndpointRouteBuilder MapAiCheck(this IEndpointRouteBuilder endpoints)
    {
        // Not in the OpenAPI document: every call uses AI quota, so it is not offered to try.
        endpoints.MapGet("/ai-check", CheckAsync)
            .RequireRateLimiting(GeminiRateLimiting.PolicyName)
            .ExcludeFromDescription();
        return endpoints;
    }

    private static async Task<IResult> CheckAsync(IChatClient model, CancellationToken cancellationToken)
    {
        try
        {
            var response = await model.GetResponseAsync("Reply with exactly one word: pong", cancellationToken: cancellationToken);
            return Results.Ok(new { reply = response.Text });
        }
        catch (AiUnavailableException ex)
        {
            return Results.Problem(ex.Message, title: "The AI is unavailable", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
