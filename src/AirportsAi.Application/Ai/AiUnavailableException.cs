namespace AirportsAi.Application.Ai;

/// <summary>
/// The AI model cannot answer just now: it is not configured, today's budget of calls is spent,
/// or the provider refused or failed. The message is fit to show the user.
/// </summary>
public sealed class AiUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
