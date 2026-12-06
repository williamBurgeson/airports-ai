using AirportsAi.Application.ReadRepositories;
using AirportsAi.Infrastructure.Ai;
using AirportsAi.Infrastructure.Persistence;
using AirportsAi.Infrastructure.Persistence.ReadRepositories;
using AirportsAi.Infrastructure.Persistence.Seeding;
using Google.GenAI;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
        var dailyCallBudget = int.TryParse(configuration[AiOptions.DailyCallBudgetSetting], out var configuredBudget)
            ? configuredBudget
            : AiOptions.DefaultDailyCallBudget;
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

            return new GuardedChatClient(
                new Client(apiKey: apiKey).AsIChatClient(model),
                provider.GetRequiredService<AiCallBudget>());
        });
    }
}
