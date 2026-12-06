using System.Threading.RateLimiting;
using AirportsAi.Presentation.RateLimiting;
using AwesomeAssertions;

namespace AirportsAi.Presentation.Tests.RateLimiting;

public class AllWindowsRateLimiterTests
{
    private static readonly TimeSpan ShortWindow = TimeSpan.FromMilliseconds(100);

    [Fact]
    public void A_Request_Is_Refused_When_Any_Window_Is_Used_Up()
    {
        using var limiter = new AllWindowsRateLimiter(Window(5, ShortWindow), Window(1, TimeSpan.FromDays(1)));

        using (var first = limiter.AttemptAcquire())
        {
            first.IsAcquired.Should().BeTrue();
        }

        using var second = limiter.AttemptAcquire();
        second.IsAcquired.Should().BeFalse("the day window allows one");
    }

    [Fact]
    public async Task It_Is_Not_Idle_While_A_Longer_Window_Still_Has_Requests_Counted()
    {
        using var limiter = new AllWindowsRateLimiter(Window(5, ShortWindow), Window(10, TimeSpan.FromDays(1)));
        using (limiter.AttemptAcquire())
        {
        }

        await Task.Delay(ShortWindow * 4, TestContext.Current.CancellationToken);

        limiter.IdleDuration.Should().BeNull("ASP.NET discards idle limiters, which would forget the day's count");
    }

    [Fact]
    public void It_Is_Idle_When_No_Window_Has_Anything_Counted()
    {
        using var limiter = new AllWindowsRateLimiter(Window(5, ShortWindow), Window(10, TimeSpan.FromDays(1)));

        limiter.IdleDuration.Should().NotBeNull("an address that has asked nothing can be discarded");
    }

    private static FixedWindowRateLimiter Window(int permits, TimeSpan length) =>
        new(new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = length });
}
