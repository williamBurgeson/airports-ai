using AirportsAi.Application.Ai;
using Microsoft.Extensions.AI;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Stands in for the AI model when no key is configured, so the rest of the app runs and the
/// AI endpoints say why they cannot answer.
/// </summary>
public sealed class NotConfiguredChatClient : IChatClient
{
    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new AiUnavailableException($"The AI model is not configured: {GeminiOptions.ApiKeySetting} is not set.");

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new AiUnavailableException($"The AI model is not configured: {GeminiOptions.ApiKeySetting} is not set.");

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
