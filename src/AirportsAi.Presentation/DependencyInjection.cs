using System.Text.Json;
using System.Text.Json.Serialization;
using AirportsAi.Presentation.Ask;
using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Cors;
using AirportsAi.Presentation.Mcp;
using AirportsAi.Presentation.OpenApi;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Presentation;

/// <summary>
/// The Presentation layer's services and endpoints. Each area sets itself up in its own folder.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        // Enums travel as camel-case names, for example "miles", in responses and the OpenAPI document.
        var enumsAsNames = new JsonStringEnumConverter(JsonNamingPolicy.CamelCase);

        services.AddControllers()
            .AddApplicationPart(typeof(DependencyInjection).Assembly)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumsAsNames));

        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumsAsNames));
        services.AddProblemDetails();
        services.Configure<DebuggingOptions>(configuration.GetSection(DebuggingOptions.SectionName));

        services.AddAirportsOpenApi();
        services.AddWebAppCors(configuration);
        services.AddDemoAuth(configuration);
        services.AddAirportsMcpServer(configuration);
        services.AddAiHost(configuration);

        return services;
    }

    /// <summary>
    /// Maps the controllers, the OpenAPI document at /openapi/v1.json, its browsable reference at
    /// /scalar, and the MCP server at /mcp.
    /// </summary>
    public static IEndpointRouteBuilder MapPresentation(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();
        endpoints.MapAirportsOpenApi();
        endpoints.MapAirportsMcpServer();

        return endpoints;
    }

    /// <summary>
    /// Serves Swagger UI at /swagger, reading the same OpenAPI document as /scalar.
    /// </summary>
    public static IApplicationBuilder UsePresentationSwaggerUi(this IApplicationBuilder app) => app.UseAirportsSwaggerUi();
}
