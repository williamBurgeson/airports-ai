using System.Text.Json;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// The model has asked for a tool, with these arguments.
/// </summary>
public sealed record CallingToolEvent(string Tool, JsonElement Arguments);
