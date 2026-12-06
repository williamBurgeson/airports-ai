namespace AirportsAi.Presentation.Ask;

/// <summary>
/// The model's answer, and every tool it called on the way, with the data each returned. A page
/// shows the answer and can build a table from the data.
/// </summary>
public sealed record AskResponse(string Answer, IReadOnlyList<AskToolCall> ToolCalls);
