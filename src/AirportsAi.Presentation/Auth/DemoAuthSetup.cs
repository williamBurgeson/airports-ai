using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AirportsAi.Presentation.Auth;

/// <summary>
/// The demo token issuer and exchange, and standard JWT bearer checks on the tokens it signs:
/// signature, issuer, audience and expiry.
/// </summary>
internal static class DemoAuthSetup
{
    /// <summary>
    /// The authentication scheme for the MCP server, which accepts only tokens for its own audience.
    /// </summary>
    public const string McpAuthenticationScheme = "McpBearer";

    public static IServiceCollection AddDemoAuth(this IServiceCollection services, IConfiguration configuration)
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
        return services;
    }
}
