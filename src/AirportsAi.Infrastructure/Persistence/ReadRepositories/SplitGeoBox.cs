using AirportsAi.Domain.Geography;

namespace AirportsAi.Infrastructure.Persistence.ReadRepositories;

/// <summary>
/// A box as plain bounds for a query. A box crossing the 180° meridian becomes two longitude
/// ranges; an ordinary box repeats its one range, so a query can always test both.
/// </summary>
internal sealed record SplitGeoBox(
    double MinLatitude,
    double MaxLatitude,
    double MinLongitude1,
    double MaxLongitude1,
    double MinLongitude2,
    double MaxLongitude2)
{
    public static SplitGeoBox From(GeoBox box)
    {
        var pieces = box.SplitAtAntimeridian();
        var first = pieces[0];
        var second = pieces.Count > 1 ? pieces[1] : first;

        return new SplitGeoBox(
            box.MinLatitude,
            box.MaxLatitude,
            first.MinLongitude,
            first.MaxLongitude,
            second.MinLongitude,
            second.MaxLongitude);
    }
}
