using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Domain.Tests.Geography;

public class GeoBoxTests
{
    [Fact]
    public void SplitAtAntimeridian_Leaves_An_Ordinary_Box_Whole()
    {
        var box = new GeoBox(40, 60, -10, 30);

        box.SplitAtAntimeridian().Should().Equal(box);
    }

    [Fact]
    public void SplitAtAntimeridian_Splits_A_Box_Crossing_The_180th_Meridian_In_Two()
    {
        var box = new GeoBox(-60, 60, 170, -170);

        box.SplitAtAntimeridian().Should().Equal(
            new GeoBox(-60, 60, 170, 180),
            new GeoBox(-60, 60, -180, -170));
    }

    [Theory]
    [InlineData(0, 175, true)]
    [InlineData(0, -175, true)]
    [InlineData(0, 0, false)]
    [InlineData(70, 175, false)]
    public void Contains_Handles_A_Box_Crossing_The_180th_Meridian(double latitude, double longitude, bool expected) =>
        new GeoBox(-60, 60, 170, -170).Contains(new GeoPoint(latitude, longitude)).Should().Be(expected);
}
