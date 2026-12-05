using AirportsAi.Api.RateLimiting;
using Google.GenAI;
using Microsoft.Extensions.AI;

namespace AirportsAi.Api.AiCheck;

/// <summary>
/// Checks that the key, the model and the route to Google all work. The prompt is fixed, so the
/// endpoint cannot be used as a general chatbot.
/// </summary>
public static class AiCheckEndpoint
{
    public static IEndpointRouteBuilder MapAiCheck(this IEndpointRouteBuilder endpoints)
    {
        // Not in the OpenAPI document: every call uses Gemini quota, so it is not offered to try.
        endpoints.MapGet("/ai-check", CheckAsync)
            .RequireRateLimiting(GeminiRateLimiting.PolicyName)
            .ExcludeFromDescription();
        return endpoints;
    }

    // The key comes from the GEMINI_API_KEY environment variable on Render, or user secrets locally.
    private static async Task<IResult> CheckAsync(IConfiguration config, CancellationToken cancellationToken)
    {
        var apiKey = config["GEMINI_API_KEY"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return Results.Problem("GEMINI_API_KEY is not set.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var model = config["Gemini:Model"]!;
        IChatClient chat = new Client(apiKey: apiKey).AsIChatClient(model);

        try
        {
            var response = await chat.GetResponseAsync("Reply with exactly one word: pong", cancellationToken: cancellationToken);
            return Results.Ok(new { model, reply = response.Text });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Problem($"{ex.GetType().Name}: {ex.Message}", title: $"Gemini call failed (model {model})", statusCode: StatusCodes.Status502BadGateway);
        }
    }
}
