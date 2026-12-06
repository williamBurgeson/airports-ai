using AirportsAi.Application.Ai;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Makes the AI model the app talks to: Gemini behind the guard that spends the daily budget,
/// retries and times out, or a stand-in that explains the key is missing. With a fallback model,
/// each model has its own guard and budget, as each has its own free-tier limits, and calls
/// overflow to the fallback when the main model is over a limit. Progress goes to whoever the app
/// registers as <see cref="IAiProgress"/>, if anyone.
/// </summary>
public sealed class AiModelFactory(
    IOptions<GeminiOptions> geminiOptions,
    IOptions<AiOptions> aiOptions,
    TimeProvider timeProvider,
    ILoggerFactory loggerFactory,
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

        string[] models = string.IsNullOrWhiteSpace(settings.FallbackModel)
            ? [settings.Model]
            : [settings.Model, settings.FallbackModel];

        // Only the last model waits out a short per-minute refusal; the others hand over at once.
        var guarded = models
            .Select((model, index) => Guarded(google, model, waitOutShortRefusals: index == models.Length - 1))
            .ToList();

        return guarded.Count == 1
            ? guarded[0]
            : new OverflowChatClient(guarded, loggerFactory.CreateLogger<OverflowChatClient>());
    }

    private GuardedChatClient Guarded(Client google, string model, bool waitOutShortRefusals) =>
        new(
            google.AsIChatClient(model),
            new AiCallBudget(aiOptions.Value.DailyCallBudget, timeProvider),
            geminiOptions.Value.CallSettings() with { WaitOutShortRefusals = waitOutShortRefusals },
            loggerFactory.CreateLogger<GuardedChatClient>(),
            progress);
}
