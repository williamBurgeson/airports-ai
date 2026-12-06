using AirportsAi.Contracts.Ask;

namespace AirportsAi.Client;

/// <summary>
/// One step in answering a question, as the API's stream reports it. The kinds are closed, so a
/// caller can switch over them; event types the client does not know are left out of the stream.
/// </summary>
public abstract record AskEvent
{
    private AskEvent()
    {
    }

    /// <summary>
    /// A try at calling the AI model is starting.
    /// </summary>
    public sealed record AskingModel(AskingModelEvent Details) : AskEvent;

    /// <summary>
    /// A try failed, and the model will be tried again after a pause.
    /// </summary>
    public sealed record RetryingModel(RetryingModelEvent Details) : AskEvent;

    /// <summary>
    /// The model has asked for a tool.
    /// </summary>
    public sealed record CallingTool(CallingToolEvent Details) : AskEvent;

    /// <summary>
    /// A tool has answered, with its data.
    /// </summary>
    public sealed record ToolResult(AskToolCall Call) : AskEvent;

    /// <summary>
    /// The last event when all went well: the answer, and every tool call made for it.
    /// </summary>
    public sealed record Answered(AskResponse Response) : AskEvent;

    /// <summary>
    /// The last event when the AI could not answer, with the reason.
    /// </summary>
    public sealed record Failed(ApiProblem Problem) : AskEvent;
}
