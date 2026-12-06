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

    public const string RetryAttemptsSetting = "Gemini:RetryAttempts";

    public const string TimeoutSecondsSetting = "Gemini:TimeoutSeconds";

    /// <summary>
    /// Tries for each call to the model, including the first, when the model is busy or slow.
    /// Google's own default.
    /// </summary>
    public const int DefaultRetryAttempts = 5;

    /// <summary>
    /// Seconds one try may take. Google's client has no timeout of its own.
    /// </summary>
    public const int DefaultTimeoutSeconds = 30;

    /// <summary>
    /// Calls to the model allowed per day (UTC), kept a little under the provider's free daily
    /// limit. One question usually takes two to four calls.
    /// </summary>
    public const int DefaultDailyCallBudget = 200;
}
