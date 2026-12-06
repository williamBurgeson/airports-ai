namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Settings for the AI model. The key is a secret: user secrets locally, the environment
/// variable GEMINI_API_KEY on the server.
/// </summary>
public sealed class AiOptions
{
    public const string ApiKeySetting = "GEMINI_API_KEY";

    public const string ModelSetting = "Gemini:Model";

    public const string DailyCallBudgetSetting = "Ai:DailyCallBudget";

    /// <summary>
    /// Calls to the model allowed per day (UTC), kept a little under the provider's free daily
    /// limit. One question usually takes two to four calls.
    /// </summary>
    public const int DefaultDailyCallBudget = 200;
}
