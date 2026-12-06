using AirportsAi.Application.ReadRepositories;
using AirportsAi.Infrastructure.Ai;
using AirportsAi.Infrastructure.Persistence;
using AirportsAi.Infrastructure.Persistence.ReadRepositories;
using AirportsAi.Infrastructure.Persistence.Seeding;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace AirportsAi.Infrastructure;

public static class DependencyInjection
{
    public const string ReferenceDataConnectionStringName = "ReferenceData";

    // A named, shared in-memory database, so every connection in the app sees the same data.
    private const string DefaultReferenceDataConnectionString = "Data Source=AirportsAiReferenceData;Mode=Memory;Cache=Shared";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ReferenceDataConnectionStringName)
            ?? DefaultReferenceDataConnectionString;

        services.AddSingleton(_ => new ReferenceDataKeepAliveConnection(connectionString));
        services.AddDbContext<ReferenceDataContext>(options => options.UseSqlite(connectionString));

        services.AddScoped<IAirportReadRepository, AirportReadRepository>();
        services.AddScoped<ITerritoryReadRepository, TerritoryReadRepository>();
        services.AddScoped<IContinentReadRepository, ContinentReadRepository>();

        services.AddAiModel(configuration);

        return services;
    }

    /// <summary>
    /// Creates the reference data database and fills it from the embedded JSON. Call once after
    /// the app is built, so bad data stops the app before it serves any request.
    /// </summary>
    public static IServiceProvider InitialiseReferenceData(this IServiceProvider services)
    {
        services.GetRequiredService<ReferenceDataKeepAliveConnection>().Open();

        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ReferenceDataContext>();
        context.Database.EnsureCreated();
        ReferenceDataSeeder.Seed(context);

        return services;
    }

    // The AI model behind IChatClient: Gemini when a key is configured, wrapped in the daily budget.
    // Swapping to another provider means changing what is created here, nothing else.
    private static void AddAiModel(this IServiceCollection services, IConfiguration configuration)
    {
        var dailyCallBudget = Setting(configuration, AiOptions.DailyCallBudgetSetting, AiOptions.DefaultDailyCallBudget);
        var callSettings = AiCallSettings.Default with
        {
            Attempts = Setting(configuration, AiOptions.RetryAttemptsSetting, AiOptions.DefaultRetryAttempts),
            TimeoutPerAttempt = TimeSpan.FromSeconds(
                Setting(configuration, AiOptions.TimeoutSecondsSetting, AiOptions.DefaultTimeoutSeconds)),
        };
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider => new AiCallBudget(dailyCallBudget, provider.GetRequiredService<TimeProvider>()));

        services.AddSingleton<IChatClient>(provider =>
        {
            var apiKey = configuration[AiOptions.ApiKeySetting];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return new NotConfiguredChatClient();
            }

            var model = configuration[AiOptions.ModelSetting]
                ?? throw new InvalidOperationException($"{AiOptions.ModelSetting} must be set.");

            // Google's client retries on its own, out of sight and with no timeout. That is turned off
            // here so the guarded client does the retrying, with the same pauses, a timeout on each
            // try, and a log line for each retry.
            var google = new Client(
                apiKey: apiKey,
                httpOptions: new HttpOptions { RetryOptions = new HttpRetryOptions { Attempts = 1 } });

            return new GuardedChatClient(
                google.AsIChatClient(model),
                provider.GetRequiredService<AiCallBudget>(),
                callSettings,
                provider.GetRequiredService<ILogger<GuardedChatClient>>());
        });
    }

    private static int Setting(IConfiguration configuration, string key, int defaultValue) =>
        int.TryParse(configuration[key], out var value) ? value : defaultValue;
}
