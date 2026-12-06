namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Settings for using AI models, whichever provider: the "Ai" section.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "Ai";

    /// <summary>
    /// Calls to the model allowed per day (UTC), kept a little under the provider's free daily
    /// limit. One question usually takes two to four calls.
    /// </summary>
    public int DailyCallBudget { get; init; } = 200;
}
