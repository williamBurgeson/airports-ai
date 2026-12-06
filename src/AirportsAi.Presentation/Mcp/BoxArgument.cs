using System.ComponentModel;

namespace AirportsAi.Presentation.Mcp;

/// <summary>
/// A latitude/longitude box, as an MCP tool argument. All four edges come together, so a box can
/// never arrive half given.
/// </summary>
public sealed record BoxArgument(
    [property: Description("Southern edge, in decimal degrees.")] double MinLatitude,
    [property: Description("Northern edge, in decimal degrees.")] double MaxLatitude,
    [property: Description("Western edge. A western edge greater than the eastern one crosses the 180° meridian.")] double MinLongitude,
    [property: Description("Eastern edge.")] double MaxLongitude);
