using AirportsAi.Application.Validation;
using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Application.Tests.Validation;

public class GeoBoxValidatorTests
{
    private readonly GeoBoxValidator _validator = new();

    [Fact]
    public void Accepts_An_Ordinary_Box() =>
        _validator.Validate(new GeoBox(40, 60, -10, 30)).IsValid.Should().BeTrue();

    [Fact]
    public void Accepts_A_Box_Crossing_The_180th_Meridian() =>
        _validator.Validate(new GeoBox(-60, 60, 170, -170)).IsValid.Should().BeTrue();

    [Fact]
    public void Rejects_A_Box_Whose_South_Edge_Is_North_Of_Its_North_Edge() =>
        _validator.Validate(new GeoBox(60, 40, -10, 30)).Errors
            .Should().ContainSingle(e => e.PropertyName == nameof(GeoBox.MaxLatitude));

    [Theory]
    [InlineData(-91, 0, 0, 0, nameof(GeoBox.MinLatitude))]
    [InlineData(0, 91, 0, 0, nameof(GeoBox.MaxLatitude))]
    [InlineData(0, 0, -181, 0, nameof(GeoBox.MinLongitude))]
    [InlineData(0, 0, 0, 181, nameof(GeoBox.MaxLongitude))]
    public void Rejects_Coordinates_Out_Of_Range(
        double minLatitude, double maxLatitude, double minLongitude, double maxLongitude, string property) =>
        _validator.Validate(new GeoBox(minLatitude, maxLatitude, minLongitude, maxLongitude)).Errors
            .Should().Contain(e => e.PropertyName == property);
}
