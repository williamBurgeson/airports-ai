namespace AirportsAi.Client.Tests.Fakes;

/// <summary>
/// A clock the test sets by hand.
/// </summary>
public sealed class SettableTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}
