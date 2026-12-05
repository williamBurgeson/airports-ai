using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AirportsAi.Api.Tests;

/// <summary>
/// The whole app in memory, with its own reference data database so no other test class shares it.
/// </summary>
public sealed class AirportsAiApiFactory : WebApplicationFactory<Program>
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting(
            $"ConnectionStrings:{Infrastructure.DependencyInjection.ReferenceDataConnectionStringName}",
            $"Data Source=ApiTests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared");

    public async Task<T> GetJsonAsync<T>(string url)
    {
        using var response = await CreateClient().GetAsync(url, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json, TestContext.Current.CancellationToken))!;
    }

    public async Task<HttpResponseMessage> GetAsync(string url) =>
        await CreateClient().GetAsync(url, TestContext.Current.CancellationToken);
}
