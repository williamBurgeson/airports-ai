namespace AirportsAi.Domain.Geography;

/// <summary>
/// A latitude/longitude box in decimal degrees. A box whose <see cref="MinLongitude"/> is greater
/// than its <see cref="MaxLongitude"/> crosses the 180° meridian, for example 170° to -170°.
/// </summary>
public readonly record struct GeoBox(double MinLatitude, double MaxLatitude, double MinLongitude, double MaxLongitude)
{
    public static readonly GeoBox World = new(-90, 90, -180, 180);

    public bool CrossesAntimeridian => MinLongitude > MaxLongitude;

    /// <summary>
    /// The box as one or two boxes that do not cross the 180° meridian, so that each can be
    /// tested with plain range comparisons.
    /// </summary>
    public IReadOnlyList<GeoBox> SplitAtAntimeridian() =>
        CrossesAntimeridian
            ? [this with { MaxLongitude = 180 }, this with { MinLongitude = -180 }]
            : [this];

    public bool Contains(GeoPoint point) =>
        point.Latitude >= MinLatitude && point.Latitude <= MaxLatitude &&
        (CrossesAntimeridian
            ? point.Longitude >= MinLongitude || point.Longitude <= MaxLongitude
            : point.Longitude >= MinLongitude && point.Longitude <= MaxLongitude);
}
