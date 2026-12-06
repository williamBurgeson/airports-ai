namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// Settings for the MCP server. <see cref="ApiBaseUrl"/> is where its tools call the REST API: the
/// app's own address, as they would call an existing API in a real product.
/// </summary>
public sealed class McpOptions
{
    public const string SectionName = "Mcp";

    public string ApiBaseUrl { get; init; } = "";
}
