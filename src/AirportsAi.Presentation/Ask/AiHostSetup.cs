using System.Threading.RateLimiting;
using AirportsAi.Application.Ai;
using AirportsAi.Presentation.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// The AI host behind POST /api/ask, its MCP client's HTTP connection, and the limit on questions
/// from each client address, a minute and a day at a time. Every visitor can sign in as the same
/// demo user, so a limit per user would be shared by all of them; a limit per address gives each
/// visitor their own, and the daily one stops any one visitor using up the day's AI allowance.
/// </summary>
internal static class AiHostSetup
{
    public static IServiceCollection AddAiHost(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(AskOptions.SectionName);
        var settings = section.Get<AskOptions>() ?? new AskOptions();
        services.Configure<AskOptions>(section);

        var httpTimeout = DebuggingOptions.From(configuration).HttpTimeout;
        services.AddHttpClient(AiHost.McpHttpClientName, client => client.Timeout = httpTimeout);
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

        return services;
    }

    private static FixedWindowRateLimiter Window(int questions, TimeSpan length) =>
        new(new FixedWindowRateLimiterOptions { PermitLimit = questions, Window = length });
}
