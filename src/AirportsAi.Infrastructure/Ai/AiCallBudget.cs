namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// Counts calls to the AI model per UTC day and refuses them once the day's budget is spent, so
/// the free tier's daily limit is never reached by surprise.
/// </summary>
public sealed class AiCallBudget(int dailyCalls, TimeProvider timeProvider)
{
    private readonly Lock _lock = new();
    private DateOnly _day;
    private int _used;

    public int DailyCalls { get; } = dailyCalls;

    /// <summary>
    /// Takes one call from today's budget. False when none are left.
    /// </summary>
    public bool TryTake()
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        lock (_lock)
        {
            if (today != _day)
            {
                _day = today;
                _used = 0;
            }

            if (_used >= DailyCalls)
            {
                return false;
            }

            _used++;
            return true;
        }
    }
}
