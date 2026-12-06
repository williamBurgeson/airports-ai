namespace AirportsAi.Infrastructure.Ai;

/// <summary>
/// How long one call to the AI model may take, and how often a busy model is tried again. The retry
/// defaults are Google's own; the timeout is ours, as Google's client has none. Random jitter on
/// each pause stops callers who failed together from all retrying together.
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
    /// <summary>
    /// Google's default: the first try and four retries.
    /// </summary>
    public const int DefaultAttempts = 5;

    /// <summary>
    /// Long enough for a slow answer; a try that takes longer has probably hung.
    /// </summary>
    public const int DefaultTimeoutSeconds = 30;

    /// <summary>
    /// Google's default pause before the first retry.
    /// </summary>
    public const int DefaultFirstPauseSeconds = 1;

    /// <summary>
    /// Google's default longest pause.
    /// </summary>
    public const int DefaultMaxPauseSeconds = 60;

    /// <summary>
    /// Google's default for the most added at random to each pause.
    /// </summary>
    public const int DefaultJitterSeconds = 1;

    public static readonly AiCallSettings Default = new(
        DefaultAttempts,
        TimeSpan.FromSeconds(DefaultTimeoutSeconds),
        TimeSpan.FromSeconds(DefaultFirstPauseSeconds),
        TimeSpan.FromSeconds(DefaultMaxPauseSeconds),
        TimeSpan.FromSeconds(DefaultJitterSeconds));

    /// <summary>
    /// Whether to wait out a short per-minute refusal and try again. True for the last or only
    /// model; false for one that another model can stand in for, which then answers at once.
    /// </summary>
    public bool WaitOutShortRefusals { get; init; } = true;

    /// <summary>
    /// The pause before the given retry, counting the first retry as 1.
    /// </summary>
    public TimeSpan PauseBefore(int retry)
    {
        var pause = FirstPause * Math.Pow(2, retry - 1) + Jitter * Random.Shared.NextDouble();
        return pause < MaxPause ? pause : MaxPause;
    }
}
