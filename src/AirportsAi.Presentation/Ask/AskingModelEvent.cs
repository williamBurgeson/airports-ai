namespace AirportsAi.Presentation.Ask;

/// <summary>
/// A try at calling the AI model is starting: try <see cref="Attempt"/> of at most <see cref="Attempts"/>.
/// </summary>
public sealed record AskingModelEvent(int Attempt, int Attempts);
