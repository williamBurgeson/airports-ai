using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AirportsAi.Application.Ai;
using AirportsAi.Presentation.Ask;
using AirportsAi.Presentation.Auth;
using AirportsAi.Presentation.Mcp;
using AirportsAi.Presentation.RateLimiting;
using AirportsAi.Presentation.Requests;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using ModelContextProtocol;
using Scalar.AspNetCore;

namespace AirportsAi.Presentation;

public static class DependencyInjection
{
    public const string OpenApiDocumentPath = "/openapi/v1.json";

    private const string BearerSchemeName = "Bearer";

    /// <summary>
    /// The authentication scheme for the MCP server, which accepts only tokens for its own audience.
    /// </summary>
    public const string McpAuthenticationScheme = "McpBearer";

    // Shown at the top of Swagger UI and Scalar. Markdown.
    private const string ApiDescription = """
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
        the AI answers 503 until midnight UTC. The free model is sometimes busy, so an answer can take a while.

        Airports, territories and continents, searchable by name, code, area and distance. The same
        operations are offered to AI assistants by an MCP server at `/mcp`, using the same tokens. Source:
        [github.com/williamBurgeson/airports-ai](https://github.com/williamBurgeson/airports-ai).
        """;

    public static IServiceCollection AddPresentation(this IServiceCollection services, IConfiguration configuration)
    {
        // Enums travel as camel-case names, for example "miles", in responses and the OpenAPI document.
        var enumsAsNames = new JsonStringEnumConverter(JsonNamingPolicy.CamelCase);

        services.AddControllers()
            .AddApplicationPart(typeof(DependencyInjection).Assembly)
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumsAsNames));

        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumsAsNames));
        services.AddProblemDetails();
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info.Title = "Airports AI";
                document.Info.Description = ApiDescription;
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

        services.AddDemoAuth(configuration);
        services.Configure<DebuggingOptions>(configuration.GetSection(DebuggingOptions.SectionName));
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
        endpoints.MapOpenApi();
        endpoints.MapScalarApiReference();

        // The MCP server, for AI assistants. It needs a token for its own audience, and is not part
        // of the REST API's document.
        endpoints.MapMcp("/mcp")
            .RequireAuthorization(new AuthorizationPolicyBuilder(McpAuthenticationScheme).RequireAuthenticatedUser().Build())
            .ExcludeFromDescription();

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

    // Standard JWT bearer checks on the tokens the demo issuer signs: signature, issuer, audience
    // and expiry.
    private static void AddDemoAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(DemoAuthOptions.SectionName);
        var settings = section.Get<DemoAuthOptions>() ?? new DemoAuthOptions();

        if (System.Text.Encoding.UTF8.GetByteCount(settings.SigningKey) < DemoAuthOptions.MinSigningKeyBytes)
        {
            throw new InvalidOperationException(
                $"{DemoAuthOptions.SectionName}:SigningKey must be set to at least {DemoAuthOptions.MinSigningKeyBytes} bytes. " +
                "Locally it comes from appsettings.Development.json or user secrets; on the server from the " +
                "environment variable DemoAuth__SigningKey.");
        }

        services.Configure<DemoAuthOptions>(section);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<DemoTokenIssuer>();
        services.AddSingleton<ITokenExchange, DemoTokenExchange>();

        // Two audiences, so a token for one service is refused by the other: the REST API (the
        // default scheme, for the controllers) and the MCP server. Claim names are kept as they are
        // in the token, such as "sub" and "role", so that [Authorize(Roles = ...)] reads "role".
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = DemoTokenIssuer.ValidationParameters(settings, settings.Audience);
            })
            .AddJwtBearer(McpAuthenticationScheme, options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = DemoTokenIssuer.ValidationParameters(settings, settings.McpAudience);
            });

        services.AddAuthorization();
    }

    // The MCP server, its tools, and the HTTP client they call the REST API with.
    private static void AddAirportsMcpServer(this IServiceCollection services, IConfiguration configuration)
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
        var httpTimeout = HttpTimeout(configuration);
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
    }

    // The AI host behind POST /api/ask, its MCP client's HTTP connection, and the limit on questions
    // from each client address, a minute and a day at a time. Every visitor can sign in as the same
    // demo user, so a limit per user would be shared by all of them; a limit per address gives each
    // visitor their own, and the daily one stops any one visitor using up the day's AI allowance.
    private static void AddAiHost(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AskOptions.SectionName);
        var settings = section.Get<AskOptions>() ?? new AskOptions();
        services.Configure<AskOptions>(section);

        services.AddHttpClient(AiHost.McpHttpClientName, client => client.Timeout = HttpTimeout(configuration));
        services.AddScoped<AiHost>();

        // The AI model reports its tries and retries here, and they reach a streamed question's events.
        services.AddSingleton<IAiProgress, HttpContextAiProgress>();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AskOptions.RateLimitPolicy, httpContext =>
                RateLimitPartition.Get(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new AllWindowsRateLimiter(
                        Window(settings.QuestionsPerMinute, TimeSpan.FromMinutes(1)),
                        Window(settings.QuestionsPerDay, TimeSpan.FromDays(1)))));
        });
    }

    private static FixedWindowRateLimiter Window(int questions, TimeSpan length) =>
        new(new FixedWindowRateLimiterOptions { PermitLimit = questions, Window = length });

    private static TimeSpan HttpTimeout(IConfiguration configuration) =>
        TimeSpan.FromSeconds(
            (configuration.GetSection(DebuggingOptions.SectionName).Get<DebuggingOptions>() ?? new DebuggingOptions()).HttpTimeoutSeconds);
}
