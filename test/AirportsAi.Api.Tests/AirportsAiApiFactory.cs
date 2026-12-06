using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AirportsAi.Presentation.Responses;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AirportsAi.Api.Tests;

/// <summary>
/// The whole app in memory, with its own reference data database so no other test class shares it.
/// Requests go as Alice, who sees everything, unless a test says otherwise; a null user sends no token.
/// </summary>
public sealed class AirportsAiApiFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "api-tests-signing-key-for-demo-tokens-only";

    public const string Alice = "alice";

    public const string Bob = "bob";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    private readonly ConcurrentDictionary<string, string> _tokens = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting(
            $"ConnectionStrings:{Infrastructure.DependencyInjection.ReferenceDataConnectionStringName}",
            $"Data Source=ApiTests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");
        builder.UseSetting("DemoAuth:SigningKey", SigningKey);
    }

    public async Task<T> GetJsonAsync<T>(string url, string? user = Alice)
    {
        using var response = await GetAsync(url, user);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json, TestContext.Current.CancellationToken))!;
    }

    public async Task<HttpResponseMessage> GetAsync(string url, string? user = Alice)
    {
        var client = CreateClient();
        if (user is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await TokenForAsync(user));
        }

        return await client.GetAsync(url, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> GetWithTokenAsync(string url, string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.GetAsync(url, TestContext.Current.CancellationToken);
    }

    public async Task<HttpResponseMessage> RequestTokenAsync(string user) =>
        await CreateClient().PostAsJsonAsync("/api/demo/token", new { user }, TestContext.Current.CancellationToken);

    private async Task<string> TokenForAsync(string user)
    {
        if (_tokens.TryGetValue(user, out var cached))
        {
            return cached;
        }

        using var response = await RequestTokenAsync(user);
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<DemoTokenResponse>(Json, TestContext.Current.CancellationToken))!.AccessToken;
        return _tokens.GetOrAdd(user, token);
    }
}
