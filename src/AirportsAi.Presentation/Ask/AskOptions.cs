namespace AirportsAi.Presentation.Ask;

/// <summary>
/// Limits on asking the AI. Each question costs several calls to the model, which come from a free
/// daily allowance.
/// </summary>
public sealed class AskOptions
{
    public const string SectionName = "Ask";

    public const string RateLimitPolicy = "ask";

    /// <summary>
    /// Questions each client address may ask per minute.
    /// </summary>
    public int QuestionsPerMinute { get; init; } = 5;

    /// <summary>
    /// Rounds of tool calls allowed for one question before the model must answer.
    /// </summary>
    public int MaxToolRounds { get; init; } = 5;
}
