using AirportsAi.Client.Chat;
using AirportsAi.Client.Session;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AirportsAi.Client;

/// <summary>
/// Registers the app's shared services, for each app head to call from its own start-up. A head
/// with somewhere safe to keep the token registers its own <see cref="ITokenStore"/> first.
/// </summary>
public static class ClientSetup
{
    public static IServiceCollection AddAirportsClient(this IServiceCollection services, Action<AirportsApiOptions>? configure = null)
    {
        var options = new AirportsApiOptions();
        configure?.Invoke(options);

        services.AddHttpClient<IAirportsApi, AirportsApiClient>(http =>
        {
            http.BaseAddress = options.BaseAddress;
            http.Timeout = options.Timeout;
        });

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ITokenStore, InMemoryTokenStore>();
        services.AddSingleton<IUserSession, DemoUserSession>();
        services.AddTransient<ChatViewModel>();

        return services;
    }
}
