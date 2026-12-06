namespace AirportsAi.Application.Ai;

/// <summary>
/// The AI model cannot answer just now: it is not configured, today's budget of calls is spent,
/// or the provider refused or failed. The message is fit to show the user.
/// </summary>
/// <param name="isOverLimit">
/// True when the model is over a usage limit: today's budget is spent, or the provider refused the
/// call for going over its per-minute or per-day limit. Another model may still answer.
/// </param>
public sealed class AiUnavailableException(string message, Exception? innerException = null, bool isOverLimit = false)
    : Exception(message, innerException)
{
    public bool IsOverLimit { get; } = isOverLimit;
}
