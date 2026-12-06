using System.Globalization;
using System.Net.Http.Headers;
using AirportsAi.Application.Ai;
using AirportsAi.Contracts.Ask;
using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Mcp;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Client;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// The AI host: it connects to the MCP server as the user, gives the model the server's tools,
/// lets the model call them until it can answer, and returns the answer with what each tool
/// returned. It reaches the MCP server with a token made by exchanging the user's, never the
/// user's own token; the model sees no token at all.
/// </summary>
public sealed class AiHost(
    IChatClient model,
    IHttpClientFactory httpClientFactory,
    IOptions<McpOptions> mcpOptions,
    IOptions<AskOptions> askOptions,
    IOptions<DebuggingOptions> debuggingOptions,
    ITokenExchange tokenExchange,
    IOptions<DemoAuthOptions> authOptions,
    TimeProvider timeProvider)
{
    public const string McpHttpClientName = "airports-mcp";

    /// <summary>
    /// Answers the question, or throws <see cref="AiUnavailableException"/> if no answer comes
    /// within the deadline, so the caller hears something rather than waiting on a busy model.
    /// With <paramref name="progress"/>, tool calls are reported as they happen, and the deadline is
    /// the longer one for a streamed question: someone who can see what is happening can wait longer.
    /// </summary>
    public async Task<AskResponse> AskAsync(
        AskRequest request,
        string? authorization,
        AskProgress? progress,
        CancellationToken cancellationToken)
    {
        var deadline = TimeSpan.FromSeconds(
            progress is null ? askOptions.Value.DeadlineSeconds : askOptions.Value.StreamDeadlineSeconds);
        using var withinDeadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        withinDeadline.CancelAfter(deadline);

        try
        {
            return await AnswerAsync(request, authorization, progress, withinDeadline.Token);
        }
        catch (Exception ex) when (withinDeadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested
            && ex is not AiUnavailableException)
        {
            throw new AiUnavailableException(
                $"The AI took longer than the {deadline.TotalSeconds:0}-second limit to answer. The free model may be busy; please try again later.",
                ex);
        }
    }

    private async Task<AskResponse> AnswerAsync(
        AskRequest request,
        string? authorization,
        AskProgress? progress,
        CancellationToken cancellationToken)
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
            new ChatOptions { Tools = [.. tools.Select(tool => new RecordingMcpTool(tool, calls, progress))] },
            cancellationToken);

        return new AskResponse(response.Text, calls);
    }

    private async Task<McpClient> ConnectToMcpServerAsync(string? authorization, CancellationToken cancellationToken)
    {
        var httpClient = httpClientFactory.CreateClient(McpHttpClientName);
        if (AuthenticationHeaderValue.TryParse(authorization, out var header) && header.Parameter is { } userToken)
        {
            var mcpToken = await tokenExchange.ExchangeAsync(
                userToken, authOptions.Value.Audience, authOptions.Value.McpAudience, TokenActors.AiHost, cancellationToken);
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", mcpToken);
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
            You answer questions about the world's airports. Take every fact about airports from the tools
            provided, never from memory: if the tools cannot answer, say so. You may use what you know
            about where places are, such as a city's latitude and longitude, to give the tools a point to
            search from.
            Look territory codes up with find_territories rather than guessing them.
            Make only the tool calls the question needs. Once a result answers the question, answer it;
            do not repeat a search from a slightly different point or with slightly different settings.
            The app shows the full results of your tool calls in a table beside your answer, so keep the
            answer short: name the few most relevant airports and say how many there are in all.
            Format answers with light Markdown only: bold, italics and short bullet or numbered lists.
            No headings, tables or code blocks; the app shows the full results in its own table.
            {where}
            Today is {timeProvider.GetUtcNow():yyyy-MM-dd} (UTC).
            """;
    }
}
