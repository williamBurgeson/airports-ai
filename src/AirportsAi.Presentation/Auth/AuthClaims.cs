namespace AirportsAi.Presentation.Auth;

/// <summary>
/// Claim names and roles in the demo tokens.
/// </summary>
public static class AuthClaims
{
    public const string Role = "role";

    /// <summary>
    /// On a token made by exchange, the service acting for the user (RFC 8693). An earlier actor
    /// is nested inside it, so the whole chain is recorded.
    /// </summary>
    public const string Actor = "act";

    /// <summary>
    /// May read everything and, once bookings exist, book charter flights.
    /// </summary>
    public const string BookerRole = "booker";

    /// <summary>
    /// May read everything.
    /// </summary>
    public const string ViewerRole = "viewer";
}
