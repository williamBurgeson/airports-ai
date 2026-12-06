using System.Text.Json;
using System.Text.Json.Serialization;
using AirportsAi.Presentation.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// The MCP server, its tools, and the HTTP client they call the REST API with.
/// </summary>
internal static class McpServerSetup
{
    public static IServiceCollection AddAirportsMcpServer(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection(McpOptions.SectionName).Get<McpOptions>() ?? new McpOptions();
        services.Configure<McpOptions>(configuration.GetSection(McpOptions.SectionName));
        if (!Uri.TryCreate(settings.ApiBaseUrl, UriKind.Absolute, out var apiBaseUrl))
        {
            throw new InvalidOperationException(
                $"{McpOptions.SectionName}:ApiBaseUrl must be set to the app's own address, for example http://localhost:5080/.");
        }

        services.AddHttpContextAccessor();
        services.AddTransient<ExchangeCallerTokenHandler>();
        var httpTimeout = DebuggingOptions.From(configuration).HttpTimeout;
        services.AddHttpClient<AirportsApiClient>(client =>
            {
                client.BaseAddress = apiBaseUrl;
                client.Timeout = httpTimeout;
            })
            .AddHttpMessageHandler<ExchangeCallerTokenHandler>();

        // Tool results carry enums as camel-case names, for example "kilometres", as the REST API's
        // responses do. Otherwise the MCP library's own settings apply. Those already hold an enum
        // converter that writes C# names, and the first converter that fits is used, so this one
        // goes in front of it.
        var toolJson = new JsonSerializerOptions(McpJsonUtilities.DefaultOptions);
        toolJson.Converters.Insert(0, new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));

        services.AddMcpServer(options => options.ServerInfo = new() { Name = "airports-ai", Version = "1.0.0" })
            .WithHttpTransport(options => options.Stateless = true)
            .WithTools<AirportTools>(toolJson);

        return services;
    }

    /// <summary>
    /// Maps the MCP server, for AI assistants, at /mcp. It needs a token for its own audience, and is
    /// not part of the REST API's document.
    /// </summary>
    public static IEndpointRouteBuilder MapAirportsMcpServer(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapMcp("/mcp")
            .RequireAuthorization(new AuthorizationPolicyBuilder(DemoAuthSetup.McpAuthenticationScheme).RequireAuthenticatedUser().Build())
            .ExcludeFromDescription();

        return endpoints;
    }
}
