namespace AirportsAi.Presentation.Auth;

/// <summary>
/// Settings for the demo token issuer and for checking its tokens. The signing key is a secret:
/// user secrets or appsettings.Development.json locally, the environment variable
/// DemoAuth__SigningKey on the server.
/// </summary>
public sealed class DemoAuthOptions
{
    public const string SectionName = "DemoAuth";

    // HMAC-SHA256 needs a key of at least 256 bits.
    public const int MinSigningKeyBytes = 32;

    public string Issuer { get; init; } = "airports-ai-demo";

    public string Audience { get; init; } = "airports-ai-api";

    public string SigningKey { get; init; } = "";

    public int TokenLifetimeMinutes { get; init; } = 60;
}
