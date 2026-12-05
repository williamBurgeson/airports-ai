using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;

namespace AirportsAi.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        // Enums travel as camel-case names, for example "miles", in responses and the OpenAPI document.
        var enumsAsNames = new JsonStringEnumConverter(JsonNamingPolicy.CamelCase);

        services.AddControllers()
            .AddApplicationPart(typeof(DependencyInjection).Assembly)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumsAsNames));

        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumsAsNames));
        services.AddProblemDetails();
        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Airports AI";
            document.Info.Description = ApiDescription;
            return Task.CompletedTask;
        }));

        return services;
    }

    public const string OpenApiDocumentPath = "/openapi/v1.json";

    // Shown at the top of Swagger UI and Scalar. Markdown.
    private const string ApiDescription = """
        **Yes, I know:** an API reference is usually switched off in production. This is a portfolio
        project, so it is left on deliberately. The data is public and every endpoint here only reads
        it, so go ahead and try them.

        Airports, territories and continents, searchable by name, code, area and distance. The same
        operations are to be offered to AI assistants through an MCP server. Source:
        [github.com/williamBurgeson/airports-ai](https://github.com/williamBurgeson/airports-ai).
        """;

    /// <summary>
    /// Maps the controllers, the OpenAPI document at /openapi/v1.json and its browsable
    /// reference at /scalar.
    /// </summary>
    public static IEndpointRouteBuilder MapPresentation(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();
        endpoints.MapOpenApi();
        endpoints.MapScalarApiReference();

        return endpoints;
    }

    /// <summary>
    /// Serves Swagger UI at /swagger, reading the same OpenAPI document as /scalar.
    /// </summary>
    public static IApplicationBuilder UsePresentationSwaggerUi(this IApplicationBuilder app) =>
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint(OpenApiDocumentPath, "Airports AI");
            options.DocumentTitle = "Airports AI";
        });
}
