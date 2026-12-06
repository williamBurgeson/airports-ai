using System.ComponentModel;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// A point, as an MCP tool argument.
/// </summary>
public sealed record PointArgument(
    [property: Description("Latitude in decimal degrees, -90 to 90.")] double Latitude,
    [property: Description("Longitude in decimal degrees, -180 to 180.")] double Longitude);
