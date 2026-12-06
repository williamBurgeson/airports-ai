using AirportsAi.Application.Ai;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Makes the AI model the app talks to: Gemini behind the guard that spends the daily budget,
/// retries and times out, or a stand-in that explains the key is missing. Progress goes to whoever
/// the app registers as <see cref="IAiProgress"/>, if anyone.
/// </summary>
public sealed class AiModelFactory(
    IOptions<GeminiOptions> geminiOptions,
    AiCallBudget budget,
    ILogger<GuardedChatClient> logger,
    IAiProgress? progress = null)
{
    public IChatClient Create()
    {
        var settings = geminiOptions.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return new NotConfiguredChatClient();
        }

        if (string.IsNullOrWhiteSpace(settings.Model))
        {
            throw new InvalidOperationException($"{GeminiOptions.SectionName}:{nameof(GeminiOptions.Model)} must be set.");
        }

        // Google's client retries on its own, out of sight and with no timeout. That is turned off
        // here so the guarded client does the retrying, with the same pauses, a timeout on each
        // try, and a log line for each retry.
        var google = new Client(
            apiKey: settings.ApiKey,
            httpOptions: new HttpOptions { RetryOptions = new HttpRetryOptions { Attempts = 1 } });

        return new GuardedChatClient(google.AsIChatClient(settings.Model), budget, settings.CallSettings(), logger, progress);
    }
}
