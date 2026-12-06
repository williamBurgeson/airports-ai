namespace AirportsAi.Presentation.Auth;

/// <summary>
/// The services that exchange a user's token to act for them.
/// </summary>
public static class TokenActors
{
    /// <summary>
    /// The AI host behind POST /api/ask, calling the MCP server.
    /// </summary>
    public const string AiHost = "airports-ai-host";

    /// <summary>
    /// The MCP server's tools, calling the REST API.
    /// </summary>
    public const string McpServer = "airports-ai-mcp-server";
}
