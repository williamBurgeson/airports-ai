namespace AirportsAi.Presentation.Auth;

/// <summary>
/// The token offered for exchange was not acceptable: forged, expired, or for the wrong audience.
/// </summary>
public sealed class TokenExchangeException(string message, Exception? innerException = null)
    : Exception(message, innerException);
