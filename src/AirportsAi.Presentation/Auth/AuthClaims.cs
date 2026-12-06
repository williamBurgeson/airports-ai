namespace AirportsAi.Presentation.Auth;

/// <summary>
/// Claim names and roles in the demo tokens.
/// </summary>
public static class AuthClaims
{
    public const string Role = "role";

    /// <summary>
    /// May read everything and, once bookings exist, book charter flights.
    /// </summary>
    public const string BookerRole = "booker";

    /// <summary>
    /// May read everything.
    /// </summary>
    public const string ViewerRole = "viewer";
}
