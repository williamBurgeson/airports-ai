namespace AirportsAi.Presentation.Responses;

/// <summary>
/// A signed token for a demo user. Send it as <c>Authorization: Bearer {AccessToken}</c> to the
/// service named in <see cref="Audience"/>.
/// </summary>
public sealed record DemoTokenResponse(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAt,
    string User,
    string Role,
    string Audience);
