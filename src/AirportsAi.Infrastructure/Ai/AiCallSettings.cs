namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// How long one call to the AI model may take, and how often a busy model is tried again. The
/// retry defaults are Google's own: 5 tries, pauses starting at 1 second and doubling up to 60,
/// each with up to 1 second added at random so that callers who failed together don't all retry
/// together.
/// </summary>
/// <param name="Attempts">Tries for each call, including the first. 1 means no retries.</param>
/// <param name="TimeoutPerAttempt">How long one try may take before it counts as failed.</param>
/// <param name="FirstPause">The pause before the first retry; each later pause doubles.</param>
/// <param name="MaxPause">The longest pause, however many retries.</param>
/// <param name="Jitter">The most added at random to each pause.</param>
public sealed record AiCallSettings(
    int Attempts,
    TimeSpan TimeoutPerAttempt,
    TimeSpan FirstPause,
    TimeSpan MaxPause,
    TimeSpan Jitter)
{
    public static readonly AiCallSettings Default = new(
        AiOptions.DefaultRetryAttempts,
        TimeSpan.FromSeconds(AiOptions.DefaultTimeoutSeconds),
        FirstPause: TimeSpan.FromSeconds(1),
        MaxPause: TimeSpan.FromSeconds(60),
        Jitter: TimeSpan.FromSeconds(1));

    /// <summary>
    /// The pause before the given retry, counting the first retry as 1.
    /// </summary>
    public TimeSpan PauseBefore(int retry)
    {
        var pause = FirstPause * Math.Pow(2, retry - 1) + Jitter * Random.Shared.NextDouble();
        return pause < MaxPause ? pause : MaxPause;
    }
}
