namespace AirportsAi.Presentation.Ask;

/// <summary>
/// Try <see cref="Attempt"/> of at most <see cref="Attempts"/> failed for the given reason; the
/// model will be tried again after <see cref="PauseSeconds"/>.
/// </summary>
public sealed record RetryingModelEvent(int Attempt, int Attempts, double PauseSeconds, string Reason);
