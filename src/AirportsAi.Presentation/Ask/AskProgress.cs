using System.Net.ServerSentEvents;
using System.Threading.Channels;
using AirportsAi.Application.Ai;
using AirportsAi.Contracts.Ask;
using Microsoft.AspNetCore.Mvc;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// What is happening with one question, as events for its stream, from the first call to the model
/// to the answer. Reports from any thread are queued; the stream reads them in order.
/// </summary>
public sealed class AskProgress : IAiProgress
{
    private readonly Channel<SseItem<object>> _events =
        Channel.CreateUnbounded<SseItem<object>>(new UnboundedChannelOptions { SingleReader = true });

    public void AskingModel(int attempt, int attempts) =>
        Send(AskEventTypes.AskingModel, new AskingModelEvent(attempt, attempts));

    public void RetryingModel(int attempt, int attempts, TimeSpan pause, string reason) =>
        Send(AskEventTypes.RetryingModel, new RetryingModelEvent(attempt, attempts, Math.Round(pause.TotalSeconds, 1), reason));

    public void CallingTool(CallingToolEvent call) => Send(AskEventTypes.CallingTool, call);

    public void ToolResult(AskToolCall call) => Send(AskEventTypes.ToolResult, call);

    /// <summary>
    /// Sends the answer and ends the stream.
    /// </summary>
    public void Answer(AskResponse response) => End(AskEventTypes.Answer, response);

    /// <summary>
    /// Sends the reason there is no answer and ends the stream.
    /// </summary>
    public void Failed(ProblemDetails problem) => End(AskEventTypes.Failed, problem);

    /// <summary>
    /// Ends the stream without a last event, when no one is left to read it.
    /// </summary>
    public void Stop() => _events.Writer.TryComplete();

    /// <summary>
    /// The events, in order, until the stream ends.
    /// </summary>
    public IAsyncEnumerable<SseItem<object>> ReadAllAsync(CancellationToken cancellationToken) =>
        _events.Reader.ReadAllAsync(cancellationToken);

    private void Send(string eventType, object data) => _events.Writer.TryWrite(new SseItem<object>(data, eventType));

    private void End(string eventType, object data)
    {
        Send(eventType, data);
        _events.Writer.TryComplete();
    }
}
