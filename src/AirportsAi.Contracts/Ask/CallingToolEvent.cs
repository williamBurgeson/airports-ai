using System.Text.Json;

namespace AirportsAi.Contracts.Ask;

/// <summary>
/// The model has asked for a tool, with these arguments.
/// </summary>
public sealed record CallingToolEvent(string Tool, JsonElement Arguments);
