using System.Threading.RateLimiting;

namespace AirportsAi.Presentation.RateLimiting;

/// <summary>
/// Several limiters, such as a per-minute and a per-day window, that must all allow a request. It is
/// idle only when every one of them is: ASP.NET discards limiters that have been idle for a few
/// seconds, and the built-in chain counts as idle as soon as any one limiter is, which would throw
/// away a day window's count whenever the minute window was quiet.
/// </summary>
public sealed class AllWindowsRateLimiter : RateLimiter
{
    private readonly RateLimiter[] _windows;
    private readonly RateLimiter _chain;

    public AllWindowsRateLimiter(params RateLimiter[] windows)
    {
        _windows = windows;
        _chain = CreateChained(windows);
    }

    public override TimeSpan? IdleDuration =>
        _windows.Any(window => window.IdleDuration is null) ? null : _chain.IdleDuration;

    public override RateLimiterStatistics? GetStatistics() => _chain.GetStatistics();

    protected override RateLimitLease AttemptAcquireCore(int permitCount) => _chain.AttemptAcquire(permitCount);

    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken) =>
        _chain.AcquireAsync(permitCount, cancellationToken);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _chain.Dispose();
            foreach (var window in _windows)
            {
                window.Dispose();
            }
        }

        base.Dispose(disposing);
    }
}
