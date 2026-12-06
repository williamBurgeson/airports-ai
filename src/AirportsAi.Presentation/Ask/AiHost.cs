using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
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

        var response = await modelWithTools.GetResponseAsync(
            messages, new ChatOptions { Tools = [.. tools] }, cancellationToken);

        return new AskResponse(response.Text, ToolCalls(response.Messages));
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

    // Pairs each call the model made with its result, in the order they happened.
    private static List<AskToolCall> ToolCalls(IEnumerable<ChatMessage> messages)
    {
        var contents = messages.SelectMany(m => m.Contents).ToList();
        var results = contents.OfType<FunctionResultContent>().ToDictionary(r => r.CallId);

        return contents.OfType<FunctionCallContent>()
            .Select(call =>
            {
                var (isError, result) = results.TryGetValue(call.CallId, out var found)
                    ? ReadResult(found)
                    : (true, JsonSerializer.SerializeToElement("The tool was not run."));
                return new AskToolCall(call.Name, JsonSerializer.SerializeToElement(call.Arguments), isError, result);
            })
            .ToList();
    }

    // An MCP tool result carries its data as text; when that text is JSON it is returned as JSON.
    private static (bool IsError, JsonElement Result) ReadResult(FunctionResultContent found)
    {
        if (found.Exception is not null)
        {
            return (true, JsonSerializer.SerializeToElement(found.Exception.Message));
        }

        var result = found.Result is JsonElement element ? element : JsonSerializer.SerializeToElement(found.Result);
        if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("content", out var content))
        {
            return (false, result);
        }

        var isError = result.TryGetProperty("isError", out var flag) && flag.ValueKind == JsonValueKind.True;
        var text = string.Concat(content.EnumerateArray()
            .Where(block => block.TryGetProperty("text", out _))
            .Select(block => block.GetProperty("text").GetString()));

        try
        {
            return (isError, JsonDocument.Parse(text).RootElement.Clone());
        }
        catch (JsonException)
        {
            return (isError, JsonSerializer.SerializeToElement(text));
        }
    }
}
