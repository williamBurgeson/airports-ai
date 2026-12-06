using AirportsAi.Application.Ai;
using Microsoft.Extensions.AI;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Wraps the AI model so that each call spends from the daily budget, and so that any failure,
/// such as the provider's own quota or a busy model, arrives as one exception the caller can
/// show the user.
/// </summary>
public sealed class GuardedChatClient(IChatClient innerClient, AiCallBudget budget) : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (!budget.TryTake())
        {
            throw new AiUnavailableException(
                "Today's allowance of free AI calls has been used up. Please try again tomorrow.");
        }

        try
        {
            return await base.GetResponseAsync(messages, options, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not AiUnavailableException)
        {
            throw new AiUnavailableException($"The AI model could not answer: {ex.Message}", ex);
        }
    }

    public override IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Streaming is not used.");
}
