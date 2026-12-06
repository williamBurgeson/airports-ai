namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Counts calls to the AI model per day and refuses them once the day's budget is spent, so the
/// free tier's daily limit is never reached by surprise. Days run midnight to midnight Pacific
/// time, as Google's free-tier days do.
/// </summary>
public sealed class AiCallBudget(int dailyCalls, TimeProvider timeProvider)
{
    private static readonly TimeZoneInfo GoogleDay = PacificTime();

    private readonly Lock _lock = new();
    private DateOnly _day;
    private int _used;

    public int DailyCalls { get; } = dailyCalls;

    /// <summary>
    /// Takes one call from today's budget. False when none are left.
    /// </summary>
    public bool TryTake()
    {
        lock (_lock)
        {
            StartTodayIfNew();
            if (_used >= DailyCalls)
            {
                return false;
            }

            _used++;
            return true;
        }
    }

    /// <summary>
    /// Spends the rest of today's budget, for when the provider says its daily limit is reached
    /// before our count does: after a restart, for example, which starts the count again.
    /// </summary>
    public void UseUpToday()
    {
        lock (_lock)
        {
            StartTodayIfNew();
            _used = DailyCalls;
        }
    }

    private void StartTodayIfNew()
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), GoogleDay).DateTime);
        if (today != _day)
        {
            _day = today;
            _used = 0;
        }
    }

    // The IANA name works on Linux, as on Render, and on Windows through .NET's built-in conversion.
    private static TimeZoneInfo PacificTime() =>
        TimeZoneInfo.TryFindSystemTimeZoneById("America/Los_Angeles", out var pacific) ? pacific : TimeZoneInfo.Utc;
}
