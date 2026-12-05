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
        services.AddOpenApi();

        return services;
    }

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
}
