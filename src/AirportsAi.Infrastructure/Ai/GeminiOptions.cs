namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Settings for Google's Gemini models: the "Gemini" section, plus the key. The key is a secret:
/// user secrets locally, the environment variable GEMINI_API_KEY on the server.
/// </summary>
public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    public const string ApiKeySetting = "GEMINI_API_KEY";

    /// <summary>
    /// The key, from <see cref="ApiKeySetting"/>. Without it the app runs, but cannot answer
    /// questions.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// The model to use, for example a flash model, which is quick and on the free tier.
    /// </summary>
    public string? Model { get; init; }

    /// <summary>
    /// A second model, with its own free-tier limits, that takes calls when <see cref="Model"/> is
    /// over its per-minute or per-day limit. Leave out for one model only.
    /// </summary>
    public string? FallbackModel { get; init; }

    /// <summary>
    /// Tries for each call to the model, including the first, when the model is busy or slow.
    /// </summary>
    public int RetryAttempts { get; init; } = AiCallSettings.DefaultAttempts;

    /// <summary>
    /// Seconds one try may take. Google's client has no timeout of its own.
    /// </summary>
    public int TimeoutSeconds { get; init; } = AiCallSettings.DefaultTimeoutSeconds;

    public AiCallSettings CallSettings() =>
        AiCallSettings.Default with
        {
            Attempts = RetryAttempts,
            TimeoutPerAttempt = TimeSpan.FromSeconds(TimeoutSeconds),
        };
}
