using System.Globalization;
using System.Text.RegularExpressions;
using Google.GenAI;

namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Google's refusal of a call for going over a free-tier limit (HTTP 429), as its error details
/// describe it: how long to wait before trying again, and whether the limit is the daily one.
/// </summary>
/// <param name="RetryAfter">The wait Google suggests, when it gives one.</param>
/// <param name="IsDailyLimit">True when the requests-per-day limit is the one reached.</param>
public sealed partial record QuotaRefusal(TimeSpan? RetryAfter, bool IsDailyLimit)
{
    private const int TooManyRequests = 429;

    /// <summary>
    /// The refusal, or null when the exception is not Google refusing a call over a limit.
    /// </summary>
    public static QuotaRefusal? From(Exception exception)
    {
        if (exception is not ApiException { StatusCode: TooManyRequests } refusal)
        {
            return null;
        }

        var delay = RetryDelay().Match(refusal.Message);
        return new QuotaRefusal(
            delay.Success
                ? TimeSpan.FromSeconds(double.Parse(delay.Groups["seconds"].Value, CultureInfo.InvariantCulture))
                : null,
            DailyQuota().IsMatch(refusal.Message));
    }

    // The details Google attaches, for example "retryDelay":"53241s" and
    // "quotaId":"GenerateRequestsPerDayPerProjectPerModel-FreeTier".
    [GeneratedRegex("""
        "retryDelay"\s*:\s*"(?<seconds>\d+(\.\d+)?)s"
        """)]
    private static partial Regex RetryDelay();

    [GeneratedRegex("""
        "quotaId"\s*:\s*"[^"]*PerDay
        """)]
    private static partial Regex DailyQuota();
}
