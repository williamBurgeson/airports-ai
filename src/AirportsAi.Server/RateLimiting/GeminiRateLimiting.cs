using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace AirportsAi.Server.RateLimiting;

/// <summary>
/// Every call to Gemini uses free-tier quota, so callers get a few requests a minute between them.
/// </summary>
public static class GeminiRateLimiting
{
    public const string PolicyName = "gemini";

    public static IServiceCollection AddGeminiRateLimiting(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(PolicyName, limiter =>
            {
                limiter.PermitLimit = 5;
                limiter.Window = TimeSpan.FromMinutes(1);
            });
        });
}
