using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirportsAi.Api.Tests.Fakes;
using AirportsAi.Contracts.Auth;
using AirportsAi.Presentation.Ask;
using AirportsAi.Presentation.Mcp;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Api.Tests;

/// <summary>
/// The whole app in memory, with its own reference data database so no other test class shares it.
/// Requests carry Alice's token unless a test names another user; a null user sends no token.
/// </summary>
public sealed class AirportsAiApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "api-tests-signing-key-for-demo-tokens-only";

    public const string Alice = "alice";

    public const string Bob = "bob";

    /// <summary>
    /// Where the web app is served from, which the API lets browsers call it from.
    /// </summary>
    public const string WebAppOrigin = "https://web-app.test";

    /// <summary>
    /// Tokens for the REST API and /api/ask.
    /// </summary>
    public const string ApiAudience = "api";

    /// <summary>
    /// Tokens for the MCP server.
    /// </summary>
    public const string McpAudience = "mcp";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly ConcurrentDictionary<string, string> _tokens = new();

    /// <summary>
    /// The AI model the app uses in tests: scripted, so no real model is called.
    /// </summary>
    public ScriptedChatClient Model { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(
            $"ConnectionStrings:{Infrastructure.DependencyInjection.ReferenceDataConnectionStringName}",
            $"Data Source=ApiTests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        builder.UseSetting("DemoAuth:SigningKey", SigningKey);
        builder.UseSetting("Mcp:ApiBaseUrl", "http://localhost/");
        builder.UseSetting("Ask:QuestionsPerMinute", "1000");
        builder.UseSetting("Ask:QuestionsPerDay", "1000");
        builder.UseSetting("Ask:DeadlineSeconds", "90");
        builder.UseSetting("Cors:AllowedOrigins:0", WebAppOrigin);

        // The MCP tools call the REST API, and the AI host calls the MCP server, over HTTP; in the
        // test host that HTTP goes to the in-memory server rather than a network port. The server is
        // the one this app runs on, so a copy made with WithWebHostBuilder calls itself.
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient<AirportsApiClient>().ConfigurePrimaryHttpMessageHandler(InMemoryServer);
            services.AddHttpClient(AiHost.McpHttpClientName).ConfigurePrimaryHttpMessageHandler(InMemoryServer);
            services.AddSingleton<IChatClient>(Model);
        });
    }

    private static HttpMessageHandler InMemoryServer(IServiceProvider services) =>
        ((TestServer)services.GetRequiredService<IServer>()).CreateHandler();

    public async Task<T> GetJsonAsync<T>(string url, string? user = Alice)
    {
        using var response = await GetAsync(url, user);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json, TestContext.Current.CancellationToken))!;
    }

    public async Task<HttpResponseMessage> GetAsync(string url, string? user = Alice) =>
        await (await ClientForAsync(user)).GetAsync(url, TestContext.Current.CancellationToken);

    public async Task<HttpResponseMessage> GetWithTokenAsync(string url, string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.GetAsync(url, TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// An HTTP client for the app under test, carrying the user's token for the audience unless the
    /// user is null.
    /// </summary>
    public async Task<HttpClient> ClientForAsync(string? user = Alice, string audience = ApiAudience)
    {
        var client = CreateClient();
        if (user is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenForAsync(user, audience));
        }

        return client;
    }

    public async Task<HttpResponseMessage> RequestTokenAsync(string user, string? audience = null) =>
        await CreateClient().PostAsJsonAsync("/api/demo/token", new { user, audience }, TestContext.Current.CancellationToken);

    public async Task<string> TokenForAsync(string user, string audience = ApiAudience)
    {
        var key = $"{user}|{audience}";
        if (_tokens.TryGetValue(key, out var cached))
        {
            return cached;
        }

        using var response = await RequestTokenAsync(user, audience);
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<DemoTokenResponse>(Json, TestContext.Current.CancellationToken))!.AccessToken;
        return _tokens.GetOrAdd(key, token);
    }
}
