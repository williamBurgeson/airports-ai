namespace AirportsAi.Presentation.Requests;

/// <summary>
/// Body of <c>POST /api/demo/token</c>: which demo user to sign in as, for example "alice" or "bob",
/// and which service the token is for: "api" (the default) for the REST API and /api/ask, or "mcp"
/// for the MCP server.
/// </summary>
public sealed record DemoTokenRequest(string User, string? Audience = null);
