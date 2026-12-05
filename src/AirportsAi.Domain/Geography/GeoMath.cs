namespace AirportsAi.Domain.Geography;

/// <summary>
/// Distances on the Earth's surface, treating it as a sphere.
/// </summary>
public static class GeoMath
{
    public const double EarthRadiusKilometres = 6371;

    public const double KilometresPerMile = 1.609344;

    public const double KilometresPerNauticalMile = 1.852;

    /// <summary>
    /// Half the Earth's circumference: no two points are further apart than this.
    /// </summary>
    public const double MaxDistanceKilometres = Math.PI * EarthRadiusKilometres;

    private const double KilometresPerDegreeOfLatitude = MaxDistanceKilometres / 180;

    /// <summary>
    /// The great-circle distance between two points (haversine formula).
    /// </summary>
    public static double DistanceKilometres(GeoPoint from, GeoPoint to)
    {
        var latitude1 = ToRadians(from.Latitude);
        var latitude2 = ToRadians(to.Latitude);
        var deltaLatitude = ToRadians(to.Latitude - from.Latitude);
        var deltaLongitude = ToRadians(to.Longitude - from.Longitude);

        var h = Math.Pow(Math.Sin(deltaLatitude / 2), 2) +
                Math.Cos(latitude1) * Math.Cos(latitude2) * Math.Pow(Math.Sin(deltaLongitude / 2), 2);

        return EarthRadiusKilometres * 2 * Math.Atan2(Math.Sqrt(h), Math.Sqrt(1 - h));
    }

    public static double ToKilometres(double distance, DistanceUnit unit) => unit switch
    {
        DistanceUnit.Kilometres => distance,
        DistanceUnit.Miles => distance * KilometresPerMile,
        DistanceUnit.NauticalMiles => distance * KilometresPerNauticalMile,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown distance unit."),
    };

    public static double FromKilometres(double kilometres, DistanceUnit unit) => unit switch
    {
        DistanceUnit.Kilometres => kilometres,
        DistanceUnit.Miles => kilometres / KilometresPerMile,
        DistanceUnit.NauticalMiles => kilometres / KilometresPerNauticalMile,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, "Unknown distance unit."),
    };

    /// <summary>
    /// A box containing every point within the radius of the centre. It is slightly larger than
    /// the circle, so points inside it still need their exact distance checked.
    /// </summary>
    public static GeoBox BoundingBox(GeoPoint centre, double radiusKilometres)
    {
        if (radiusKilometres >= MaxDistanceKilometres)
        {
            return GeoBox.World;
        }

        var latitudeDelta = radiusKilometres / KilometresPerDegreeOfLatitude;
        var minLatitude = centre.Latitude - latitudeDelta;
        var maxLatitude = centre.Latitude + latitudeDelta;

        // A circle that reaches a pole covers every longitude.
        if (minLatitude <= -90 || maxLatitude >= 90)
        {
            return new GeoBox(Math.Max(minLatitude, -90), Math.Min(maxLatitude, 90), -180, 180);
        }

        // Degrees of longitude shrink towards the poles, so the widest point of the circle sets
        // the longitude range.
        var angularRadius = radiusKilometres / EarthRadiusKilometres;
        var longitudeDelta = ToDegrees(Math.Asin(Math.Sin(angularRadius) / Math.Cos(ToRadians(centre.Latitude))));

        if (double.IsNaN(longitudeDelta) || longitudeDelta >= 180)
        {
            return new GeoBox(minLatitude, maxLatitude, -180, 180);
        }

        return new GeoBox(
            minLatitude,
            maxLatitude,
            NormaliseLongitude(centre.Longitude - longitudeDelta),
            NormaliseLongitude(centre.Longitude + longitudeDelta));
    }

    /// <summary>
    /// The same longitude expressed between -180° and 180°.
    /// </summary>
    public static double NormaliseLongitude(double longitude)
    {
        var normalised = (longitude + 180) % 360;
        if (normalised < 0)
        {
            normalised += 360;
        }

        return normalised - 180;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;

    private static double ToDegrees(double radians) => radians * 180 / Math.PI;
}
