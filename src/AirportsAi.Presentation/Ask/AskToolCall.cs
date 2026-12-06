using System.Text.Json;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// One tool the model called: its name and arguments, and what came back. When the call failed,
/// <see cref="IsError"/> is true and <see cref="Result"/> holds the error message.
/// </summary>
public sealed record AskToolCall(string Tool, JsonElement Arguments, bool IsError, JsonElement Result);
