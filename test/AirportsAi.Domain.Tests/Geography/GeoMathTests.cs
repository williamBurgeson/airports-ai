using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Domain.Tests.Geography;

public class GeoMathTests
{
    private static readonly GeoPoint London = new(51.5074, -0.1278);
    private static readonly GeoPoint Paris = new(48.8566, 2.3522);

    [Fact]
    public void DistanceKilometres_London_To_Paris_Is_About_344() =>
        GeoMath.DistanceKilometres(London, Paris).Should().BeApproximately(343.56, 0.01);

    [Fact]
    public void DistanceKilometres_Is_The_Same_Both_Ways() =>
        GeoMath.DistanceKilometres(Paris, London).Should().BeApproximately(GeoMath.DistanceKilometres(London, Paris), 1e-9);

    [Fact]
    public void DistanceKilometres_From_A_Point_To_Itself_Is_Zero() =>
        GeoMath.DistanceKilometres(London, London).Should().Be(0);

    [Fact]
    public void DistanceKilometres_To_The_Opposite_Side_Of_The_Earth_Is_The_Maximum() =>
        GeoMath.DistanceKilometres(new GeoPoint(0, 0), new GeoPoint(0, 180))
            .Should().BeApproximately(GeoMath.MaxDistanceKilometres, 1e-6);

    [Theory]
    [InlineData(DistanceUnit.Kilometres, 1, 1)]
    [InlineData(DistanceUnit.Miles, 1, 1.609344)]
    [InlineData(DistanceUnit.NauticalMiles, 1, 1.852)]
    public void ToKilometres_Converts_Each_Unit(DistanceUnit unit, double distance, double expectedKilometres) =>
        GeoMath.ToKilometres(distance, unit).Should().BeApproximately(expectedKilometres, 1e-9);

    [Theory]
    [InlineData(DistanceUnit.Kilometres)]
    [InlineData(DistanceUnit.Miles)]
    [InlineData(DistanceUnit.NauticalMiles)]
    public void FromKilometres_Reverses_ToKilometres(DistanceUnit unit) =>
        GeoMath.FromKilometres(GeoMath.ToKilometres(123.4, unit), unit).Should().BeApproximately(123.4, 1e-9);

    [Fact]
    public void ToKilometres_Rejects_An_Unknown_Unit() =>
        FluentActions.Invoking(() => GeoMath.ToKilometres(1, DistanceUnit.Unknown))
            .Should().Throw<ArgumentOutOfRangeException>();

    [Theory]
    [InlineData(180, -180)]
    [InlineData(190, -170)]
    [InlineData(-190, 170)]
    [InlineData(540, -180)]
    [InlineData(45, 45)]
    public void NormaliseLongitude_Brings_Longitudes_Between_Minus_180_And_180(double longitude, double expected) =>
        GeoMath.NormaliseLongitude(longitude).Should().BeApproximately(expected, 1e-9);

    [Fact]
    public void BoundingBox_Contains_Points_On_The_Circle_In_Every_Direction()
    {
        const double radiusKilometres = 500;
        var box = GeoMath.BoundingBox(London, radiusKilometres);

        // Points just inside the circle, every 15° of bearing.
        for (var bearing = 0; bearing < 360; bearing += 15)
        {
            var point = Destination(London, bearing, radiusKilometres * 0.999);
            box.Contains(point).Should().BeTrue($"the point at bearing {bearing}° is inside the circle");
        }
    }

    [Fact]
    public void BoundingBox_Near_The_180th_Meridian_Crosses_It()
    {
        var fiji = new GeoPoint(-18.1416, 178.4419);

        var box = GeoMath.BoundingBox(fiji, 500);

        box.CrossesAntimeridian.Should().BeTrue();
        box.Contains(new GeoPoint(-18.1416, -179.5)).Should().BeTrue("the point is about 210 km east of the centre");
    }

    [Fact]
    public void BoundingBox_Reaching_A_Pole_Covers_Every_Longitude()
    {
        var alert = new GeoPoint(82.518, -62.281);

        var box = GeoMath.BoundingBox(alert, 1000);

        box.MaxLatitude.Should().Be(90);
        (box.MinLongitude, box.MaxLongitude).Should().Be((-180, 180));
    }

    [Fact]
    public void BoundingBox_With_A_Radius_Beyond_Half_The_Earth_Is_The_Whole_World() =>
        GeoMath.BoundingBox(London, 25000).Should().Be(GeoBox.World);

    // The point reached by travelling the distance from the start on the bearing.
    private static GeoPoint Destination(GeoPoint start, double bearingDegrees, double kilometres)
    {
        var angular = kilometres / GeoMath.EarthRadiusKilometres;
        var bearing = bearingDegrees * Math.PI / 180;
        var latitude1 = start.Latitude * Math.PI / 180;
        var longitude1 = start.Longitude * Math.PI / 180;

        var latitude2 = Math.Asin(Math.Sin(latitude1) * Math.Cos(angular) +
                                  Math.Cos(latitude1) * Math.Sin(angular) * Math.Cos(bearing));
        var longitude2 = longitude1 + Math.Atan2(
            Math.Sin(bearing) * Math.Sin(angular) * Math.Cos(latitude1),
            Math.Cos(angular) - Math.Sin(latitude1) * Math.Sin(latitude2));

        return new GeoPoint(latitude2 * 180 / Math.PI, GeoMath.NormaliseLongitude(longitude2 * 180 / Math.PI));
    }
}
