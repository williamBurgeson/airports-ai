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

    /// <summary>
    /// The audience of tokens for the REST API.
    /// </summary>
    public string Audience { get; init; } = "airports-ai-api";

    /// <summary>
    /// The audience of tokens for the MCP server. A token for one audience is refused by the other.
    /// </summary>
    public string McpAudience { get; init; } = "airports-ai-mcp";

    public string SigningKey { get; init; } = "";

    public int TokenLifetimeMinutes { get; init; } = 60;

    /// <summary>
    /// How long a token made by exchange lasts. Short, because it is made for one piece of work.
    /// </summary>
    public int ExchangedTokenLifetimeMinutes { get; init; } = 5;
}
