using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Client;

/// <summary>
/// Registers the app's shared services, for each app head to call from its own start-up.
/// </summary>
public static class ClientSetup
{
    public static IServiceCollection AddAirportsClient(this IServiceCollection services, Action<AirportsApiOptions>? configure = null)
    {
        var options = new AirportsApiOptions();
        configure?.Invoke(options);

        services.AddHttpClient<AirportsApiClient>(http =>
        {
            http.BaseAddress = options.BaseAddress;
            http.Timeout = options.Timeout;
        });

        return services;
    }
}
