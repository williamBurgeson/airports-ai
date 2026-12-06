using AirportsAi.Application.Ai;
using Google.GenAI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Wraps the AI model so that each try spends from the daily budget, a busy or slow model is tried
/// again a few times after short pauses, and any failure arrives as one exception the caller can
/// show the user. Each try and retry is logged and reported as progress.
/// </summary>
public sealed class GuardedChatClient(
    IChatClient innerClient,
    AiCallBudget budget,
    AiCallSettings? settings = null,
    ILogger<GuardedChatClient>? logger = null,
    IAiProgress? progress = null) : DelegatingChatClient(innerClient)
{
    // Busy, rate-limited or failing on Google's side: worth another try. Anything else, such as a
    // bad request or a bad key, would fail the same way again.
    private static readonly HashSet<int> RetryableStatusCodes = [408, 429, 500, 502, 503, 504];

    private readonly AiCallSettings _settings = settings ?? AiCallSettings.Default;
    private readonly ILogger _logger = logger ?? NullLogger<GuardedChatClient>.Instance;

    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            if (!budget.TryTake())
            {
                throw new AiUnavailableException(
                    "Today's allowance of free AI calls has been used up. Please try again tomorrow.",
                    isOverLimit: true);
            }

            progress?.AskingModel(attempt, _settings.Attempts);
            using var attemptTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            attemptTimeout.CancelAfter(_settings.TimeoutPerAttempt);

            try
            {
                return await base.GetResponseAsync(messages, options, attemptTimeout.Token);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is not AiUnavailableException)
            {
                var timedOut = attemptTimeout.IsCancellationRequested;
                var reason = timedOut
                    ? $"The AI model did not answer within {_settings.TimeoutPerAttempt.TotalSeconds:0} seconds."
                    : $"The AI model could not answer: {ex.Message}";

                // Over a free-tier limit, Google says how long to wait. The daily limit lasts until
                // midnight Pacific, and so does today's budget; a wait longer than our longest pause
                // is not worth waiting out either.
                var refusal = QuotaRefusal.From(ex);
                if (refusal is { IsDailyLimit: true })
                {
                    budget.UseUpToday();
                }

                var giveUp = attempt >= _settings.Attempts
                    || !(timedOut || IsRetryable(ex))
                    || refusal is { IsDailyLimit: true }
                    || refusal?.RetryAfter > _settings.MaxPause
                    || (refusal is not null && !_settings.WaitOutShortRefusals);
                if (giveUp)
                {
                    throw new AiUnavailableException(
                        attempt > 1 ? $"{reason} (tried {attempt} times)" : reason,
                        ex,
                        isOverLimit: refusal is not null);
                }

                var pause = _settings.PauseBefore(attempt);
                if (refusal?.RetryAfter > pause)
                {
                    pause = refusal.RetryAfter.Value;
                }

                _logger.LogWarning(
                    "AI model call {Attempt} of {Attempts} failed ({Reason}); trying again in {Pause:0.0} seconds.",
                    attempt, _settings.Attempts, reason, pause.TotalSeconds);
                progress?.RetryingModel(attempt, _settings.Attempts, pause, reason);
                await Task.Delay(pause, cancellationToken);
            }
        }
    }

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Streaming is not used.");

    private static bool IsRetryable(Exception ex) =>
        ex is ApiException api && RetryableStatusCodes.Contains(api.StatusCode);
}
