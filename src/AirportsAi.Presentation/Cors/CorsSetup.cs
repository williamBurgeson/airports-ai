using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Presentation.Cors;

/// <summary>
/// Lets the web app, served from another address (GitHub Pages), call the API from the browser.
/// Only the origins in settings are allowed; with none, browsers may not call the API from pages
/// elsewhere, and other clients are unaffected.
/// </summary>
internal static class CorsSetup
{
    public const string SectionName = "Cors";

    public static IServiceCollection AddWebAppCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection($"{SectionName}:AllowedOrigins").Get<string[]>() ?? [];

        return services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()));
    }
}
