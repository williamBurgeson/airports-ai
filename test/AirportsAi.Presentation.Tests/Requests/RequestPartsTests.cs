using AirportsAi.Application.Errors;
using AirportsAi.Application.Paging;
using AirportsAi.Domain.Geography;
using AirportsAi.Presentation.Requests;
using AwesomeAssertions;

namespace AirportsAi.Presentation.Tests.Requests;

public class RequestPartsTests
{
    [Fact]
    public void No_Box_Edges_Give_No_Box() =>
        RequestParts.Box(null, null, null, null).Value.Should().BeNull();

    [Fact]
    public void All_Four_Box_Edges_Give_A_Box() =>
        RequestParts.Box(-60, 60, 170, -170).Value.Should().Be(new GeoBox(-60, 60, 170, -170));

    [Theory]
    [InlineData(1d, null, null, null)]
    [InlineData(1d, 2d, 3d, null)]
    [InlineData(null, null, null, 4d)]
    public void Only_Some_Box_Edges_Are_A_Validation_Error(double? minLat, double? maxLat, double? minLon, double? maxLon) =>
        RequestParts.Box(minLat, maxLat, minLon, maxLon).Errors.Should().ContainSingle()
            .Which.Should().BeOfType<ValidationError>();

    [Fact]
    public void No_Paging_Parameters_Give_No_Page() =>
        RequestParts.Page(null, null).Should().BeNull();

    [Fact]
    public void A_Page_Size_Alone_Starts_At_The_First_Page() =>
        RequestParts.Page(null, 10).Should().Be(new PageRequest(0, 10));

    [Fact]
    public void A_Page_Index_Alone_Uses_The_Default_Size() =>
        RequestParts.Page(2, null).Should().Be(new PageRequest(2, PageRequest.DefaultPageSize));

    [Fact]
    public void An_Empty_List_Is_No_Filter() =>
        RequestParts.List([]).Should().BeNull();
}
