namespace AirportsAi.Presentation.Ask;

/// <summary>
/// The kinds of event POST /api/ask/stream sends, in the order a question usually produces them.
/// </summary>
public static class AskEventTypes
{
    /// <summary>
    /// A try at calling the AI model is starting. Data: <see cref="AskingModelEvent"/>.
    /// </summary>
    public const string AskingModel = "askingModel";

    /// <summary>
    /// A try failed and the model will be tried again after a pause. Data: <see cref="RetryingModelEvent"/>.
    /// </summary>
    public const string RetryingModel = "retryingModel";

    /// <summary>
    /// The model has asked for a tool. Data: <see cref="CallingToolEvent"/>.
    /// </summary>
    public const string CallingTool = "callingTool";

    /// <summary>
    /// A tool has answered. Data: <see cref="AskToolCall"/>.
    /// </summary>
    public const string ToolResult = "toolResult";

    /// <summary>
    /// The last event when all went well. Data: <see cref="AskResponse"/>, as POST /api/ask returns.
    /// </summary>
    public const string Answer = "answer";

    /// <summary>
    /// The last event when the AI could not answer. Data: problem details, as POST /api/ask's 503.
    /// Not called "error", which browsers' EventSource keeps for its own connection errors.
    /// </summary>
    public const string Failed = "failed";
}
