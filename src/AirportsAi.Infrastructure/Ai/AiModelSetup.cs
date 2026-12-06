using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// The AI model behind IChatClient and its settings. <see cref="AiModelFactory"/> gives each model
/// its own daily budget. Swapping to another provider means changing what it creates, nothing else.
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
        services.AddSingleton<AiModelFactory>();
        services.AddSingleton(provider => provider.GetRequiredService<AiModelFactory>().Create());

        return services;
    }
}
