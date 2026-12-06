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
    /// Questions each client address may ask in a day, counted from its first question. At about
    /// three model calls a question, the default is about 60% of the daily AI allowance, so no one
    /// visitor can use all of it.
    /// </summary>
    public int QuestionsPerDay { get; init; } = 90;

    /// <summary>
    /// Rounds of tool calls allowed for one question before the model must answer.
    /// </summary>
    public int MaxToolRounds { get; init; } = 5;

    /// <summary>
    /// Seconds a question may take in all, tool calls and retries included, before the answer is
    /// 503. Raise it locally to step through a question in the debugger.
    /// </summary>
    public int DeadlineSeconds { get; init; } = 90;

    /// <summary>
    /// Seconds a streamed question may take in all. Longer than <see cref="DeadlineSeconds"/>,
    /// because the asker sees each step and retry as it happens and can give up when they like.
    /// </summary>
    public int StreamDeadlineSeconds { get; init; } = 180;
}
