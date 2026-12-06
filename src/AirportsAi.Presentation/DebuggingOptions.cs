using Microsoft.Extensions.Configuration;

namespace AirportsAi.Presentation;

/// <summary>
/// Timeouts on the app's calls to itself: the AI host to the MCP server, and the MCP tools to the
/// REST API. While paused on a breakpoint further down, the caller above keeps waiting, so raise
/// these locally to step through a question. The defaults are .NET's and the MCP SDK's own.
/// </summary>
public sealed class DebuggingOptions
{
    public const string SectionName = "Debugging";

    /// <summary>
    /// How long one HTTP call may take. 100 seconds is HttpClient's default.
    /// </summary>
    public int HttpTimeoutSeconds { get; init; } = 100;

    /// <summary>
    /// How long the AI host waits to connect to the MCP server. 30 seconds is the MCP SDK's default.
    /// </summary>
    public int McpConnectionTimeoutSeconds { get; init; } = 30;

    public TimeSpan HttpTimeout => TimeSpan.FromSeconds(HttpTimeoutSeconds);

    /// <summary>
    /// The settings as configured, for use while services are still being registered.
    /// </summary>
    public static DebuggingOptions From(IConfiguration configuration) =>
        configuration.GetSection(SectionName).Get<DebuggingOptions>() ?? new DebuggingOptions();
}
