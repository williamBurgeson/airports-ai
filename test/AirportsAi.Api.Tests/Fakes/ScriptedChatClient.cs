using Microsoft.Extensions.AI;

namespace AirportsAi.Api.Tests.Fakes;

/// <summary>
/// Stands in for the AI model in tests: it follows a script instead of thinking, and records what
/// it was sent. The real tool-calling loop, MCP server and API run around it.
/// </summary>
public sealed class ScriptedChatClient : IChatClient
{
    private readonly List<(List<ChatMessage> Messages, ChatOptions? Options)> _calls = [];

    public Func<IReadOnlyList<ChatMessage>, ChatResponse> Script { get; set; } =
        _ => new ChatResponse(new ChatMessage(ChatRole.Assistant, "No script."));

    public IReadOnlyList<(List<ChatMessage> Messages, ChatOptions? Options)> Calls => _calls;

    /// <summary>
    /// How long the model takes to answer, as a slow model would.
    /// </summary>
    public TimeSpan Delay { get; set; }

    /// <summary>
    /// A model that calls one tool, then answers once it has the tool's result.
    /// </summary>
    public static Func<IReadOnlyList<ChatMessage>, ChatResponse> CallThenAnswer(
        string tool, Dictionary<string, object?> arguments, string answer) =>
        messages => messages.Any(m => m.Contents.OfType<FunctionResultContent>().Any())
            ? new ChatResponse(new ChatMessage(ChatRole.Assistant, answer))
            : new ChatResponse(new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("call-1", tool, arguments)]));

    public async Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var sent = messages.ToList();
        lock (_calls)
        {
            _calls.Add((sent, options));
        }

        await Task.Delay(Delay, cancellationToken);
        return Script(sent);
    }

    public void Reset()
    {
        lock (_calls)
        {
            _calls.Clear();
        }

        Delay = TimeSpan.Zero;
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}
