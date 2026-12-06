using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// The AI model behind IChatClient, its settings, and the daily budget it spends from. Swapping to
/// another provider means changing what <see cref="AiModelFactory"/> creates, nothing else.
/// </summary>
internal static class AiModelSetup
{
    public static IServiceCollection AddAiModel(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
        services.AddOptions<GeminiOptions>()
            .Bind(configuration.GetSection(GeminiOptions.SectionName))
            .Configure(options => options.ApiKey ??= configuration[GeminiOptions.ApiKeySetting]);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider => new AiCallBudget(
            provider.GetRequiredService<IOptions<AiOptions>>().Value.DailyCallBudget,
            provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<AiModelFactory>();
        services.AddSingleton(provider => provider.GetRequiredService<AiModelFactory>().Create());

        return services;
    }
}
