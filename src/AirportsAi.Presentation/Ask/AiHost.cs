using System.Globalization;
using System.Net.Http.Headers;
using AirportsAi.Presentation.Mcp;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// The AI host: it connects to the MCP server as the user, gives the model the server's tools,
/// lets the model call them until it can answer, and returns the answer with what each tool
/// returned. The model never sees the user's token; only the MCP client does.
/// </summary>
public sealed class AiHost(
    IChatClient model,
    IHttpClientFactory httpClientFactory,
    IOptions<McpOptions> mcpOptions,
    IOptions<AskOptions> askOptions,
    IOptions<DebuggingOptions> debuggingOptions,
    TimeProvider timeProvider)
{
    public const string McpHttpClientName = "airports-mcp";

    public async Task<AskResponse> AskAsync(AskRequest request, string? authorization, CancellationToken cancellationToken)
    {
        await using var mcp = await ConnectToMcpServerAsync(authorization, cancellationToken);
        var tools = await mcp.ListToolsAsync(cancellationToken: cancellationToken);

        using var modelWithTools = model.AsBuilder()
            .UseFunctionInvocation(configure: invoker => invoker.MaximumIterationsPerRequest = askOptions.Value.MaxToolRounds)
            .Build();

        List<ChatMessage> messages =
        [
            new(ChatRole.System, Instructions(request.Location)),
            new(ChatRole.User, request.Question),
        ];

        List<AskToolCall> calls = [];
        var response = await modelWithTools.GetResponseAsync(
            messages,
            new ChatOptions { Tools = [.. tools.Select(tool => new RecordingMcpTool(tool, calls))] },
            cancellationToken);

        return new AskResponse(response.Text, calls);
    }

    private async Task<McpClient> ConnectToMcpServerAsync(string? authorization, CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(McpHttpClientName);
        if (AuthenticationHeaderValue.TryParse(authorization, out var header))
        {
            httpClient.DefaultRequestHeaders.Authorization = header;
        }

        var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(new Uri(mcpOptions.Value.ApiBaseUrl), "mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
                ConnectionTimeout = TimeSpan.FromSeconds(debuggingOptions.Value.McpConnectionTimeoutSeconds),
            },
            httpClient,
            ownsHttpClient: true);

        return await McpClient.CreateAsync(transport, cancellationToken: cancellationToken);
    }

    private string Instructions(AskLocation? location)
    {
        var where = location is null
            ? "The user has not shared their location; if a question needs it, say so."
            : string.Create(CultureInfo.InvariantCulture,
                $"The user's location is latitude {location.Latitude}, longitude {location.Longitude}.");

        return $"""
            You answer questions about the world's airports, using only the tools provided. Do not answer
            from memory: if the tools cannot answer, say so.
            Look territory codes up with find_territories rather than guessing them.
            The app shows the full results of your tool calls in a table beside your answer, so keep the
            answer short: name the few most relevant airports and say how many there are in all.
            {where}
            Today is {timeProvider.GetUtcNow():yyyy-MM-dd} (UTC).
            """;
    }
}
