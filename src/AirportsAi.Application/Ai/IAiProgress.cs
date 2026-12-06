namespace AirportsAi.Application.Ai;

/// <summary>
/// Hears about calls to the AI model as they happen, so someone waiting can be told what is going
/// on. Reports are best effort: nothing waits for them, and when no one is listening they go nowhere.
/// </summary>
public interface IAiProgress
{
    /// <summary>
    /// A try at calling the model is starting.
    /// </summary>
    void AskingModel(int attempt, int attempts);

    /// <summary>
    /// A try failed, and the model will be tried again after the pause.
    /// </summary>
    void RetryingModel(int attempt, int attempts, TimeSpan pause, string reason);
}
