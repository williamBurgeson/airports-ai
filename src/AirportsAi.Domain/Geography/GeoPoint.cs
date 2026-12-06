namespace AirportsAi.Domain.Geography;

/// <summary>
/// A point on the Earth's surface in decimal degrees.
/// </summary>
public readonly record struct GeoPoint(double Latitude, double Longitude);
