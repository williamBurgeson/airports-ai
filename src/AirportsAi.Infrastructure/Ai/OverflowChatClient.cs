using AirportsAi.Application.Ai;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Several AI models in order of preference. Each call goes to the first, and moves on to the next
/// only when a model is over a usage limit: per minute, which passes, or per day, which lasts until
/// midnight Pacific. A model's own guard remembers its spent day, so later calls skip it at once
/// without calling it. Any other failure is reported as it is, rather than tried elsewhere.
/// </summary>
public sealed class OverflowChatClient(IReadOnlyList<IChatClient> models, ILogger<OverflowChatClient>? logger = null)
    : IChatClient
{
    private readonly ILogger _logger = logger ?? NullLogger<OverflowChatClient>.Instance;

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var sent = messages as IReadOnlyCollection<ChatMessage> ?? messages.ToList();
        for (var index = 0; ; index++)
        {
            try
            {
                return await models[index].GetResponseAsync(sent, options, cancellationToken);
            }
            catch (AiUnavailableException ex) when (ex.IsOverLimit && index < models.Count - 1)
            {
                _logger.LogInformation(
                    "AI model {Model} of {Models} is over a usage limit ({Reason}); trying the next.",
                    index + 1, models.Count, ex.Message);
            }
        }
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("Streaming is not used.");

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
        foreach (var model in models)
        {
            model.Dispose();
        }
    }
}
