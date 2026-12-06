using System.Text.Json.Nodes;
using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

namespace AirportsAi.Presentation.OpenApi;

/// <summary>
/// The REST API's OpenAPI document, and the two pages that browse it: Scalar and Swagger UI.
/// </summary>
internal static class OpenApiSetup
{
    private const string DocumentPath = "/openapi/v1.json";

    private const string Title = "Airports AI";

    private const string BearerSchemeName = "Bearer";

    // Shown at the top of Swagger UI and Scalar. Markdown.
    private const string Description = """
        **Yes, I know:** an API reference is usually switched off in production. This is a portfolio
        project, so it is left on deliberately. The data is public and every endpoint here only reads
        it, so go ahead and try them.

        **To try them:** call `POST /api/demo/token` with `{ "user": "alice" }` or `{ "user": "bob" }`,
        then paste the `accessToken` into **Authorize**. Paste only the token itself, without
        `Bearer` in front: the page adds that. The token endpoint stands in for a real identity
        provider and authenticates nobody. For the MCP server, ask for `"audience": "mcp"` instead.

        **About `POST /api/ask`:** it runs on a small free daily allowance of AI calls, shared by
        everyone who tries it, so please ask a few questions rather than many. Each address may ask a
        few a minute and a few dozen a day (429 past either), and once the day's allowance is used up
        the AI answers 503 until midnight Pacific time. The free model is sometimes busy, so an answer can take a while.

        Airports, territories and continents, searchable by name, code, area and distance. The same
        operations are offered to AI assistants by an MCP server at `/mcp`, using the same tokens. Source:
        [github.com/williamBurgeson/airports-ai](https://github.com/williamBurgeson/airports-ai).
        """;

    public static IServiceCollection AddAirportsOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = Title;
                document.Info.Description = Description;
                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
                document.Components.SecuritySchemes[BearerSchemeName] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "A token from POST /api/demo/token.",
                };
                return Task.CompletedTask;
            });

            // The token request's example body is the usual one, without the optional audience, so
            // that sending the example as it stands works.
            options.AddSchemaTransformer((schema, context, _) =>
            {
                if (context.JsonTypeInfo.Type == typeof(DemoTokenRequest))
                {
                    schema.Examples = [new JsonObject { ["user"] = DemoUsers.All[0].Id }];
                }

                return Task.CompletedTask;
            });

            // Endpoints that need a token say so, which gives them a padlock and sends the token.
            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
                {
                    operation.Security ??= [];
                    operation.Security.Add(new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(BearerSchemeName, context.Document)] = [],
                    });
                }

                return Task.CompletedTask;
            });
        });

    /// <summary>
    /// Maps the OpenAPI document at /openapi/v1.json and its browsable reference at /scalar.
    /// </summary>
    public static IEndpointRouteBuilder MapAirportsOpenApi(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapOpenApi();
        endpoints.MapScalarApiReference();
        return endpoints;
    }

    /// <summary>
    /// Serves Swagger UI at /swagger, reading the same OpenAPI document as /scalar.
    /// </summary>
    public static IApplicationBuilder UseAirportsSwaggerUi(this IApplicationBuilder app) =>
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint(DocumentPath, Title);
            options.DocumentTitle = Title;
        });
}
