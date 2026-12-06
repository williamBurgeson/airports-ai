using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using ModelContextProtocol;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// The REST API as the MCP tools see it. A refusal from the API becomes an MCP error the AI can
/// read and act on, for example a code in the wrong format.
/// </summary>
public sealed class AirportsApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public async Task<T> GetAsync<T>(ApiQuery query, CancellationToken cancellationToken) =>
        await GetOrDefaultAsync<T>(query, cancellationToken)
            ?? throw new McpException($"The airports API found nothing at {query}.");

    /// <summary>
    /// The API's answer, or default when it answers 404.
    /// </summary>
    public async Task<T?> GetOrDefaultAsync<T>(ApiQuery query, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(query.ToString(), cancellationToken);

        switch (response.StatusCode)
        {
            case HttpStatusCode.NotFound:
                return default;

            case HttpStatusCode.BadRequest:
                var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json, cancellationToken);
                var problems = problem?.Errors.SelectMany(e => e.Value.Select(message => $"{e.Key}: {message}")) ?? [];
                throw new McpException($"The airports API rejected the request. {string.Join(" ", problems)}");

            case HttpStatusCode.Unauthorized:
            case HttpStatusCode.Forbidden:
                throw new McpException("The airports API refused the request: the caller's token is missing, expired or not allowed.");
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken);
    }
}
