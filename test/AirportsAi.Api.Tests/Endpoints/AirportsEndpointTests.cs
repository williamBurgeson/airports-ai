using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Api.Tests.Endpoints;

public class AirportsEndpointTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task Search_Returns_A_Page_With_The_Total()
    {
        var page = await api.GetJsonAsync<PagedResult<AirportDto>>("/api/airports?territory=FI&pageSize=10");

        page.Items.Should().HaveCount(10).And.OnlyContain(a => a.TerritoryName == "Finland");
        page.TotalCount.Should().Be(27);
        page.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task Search_Takes_A_Repeated_Parameter_As_Alternatives() =>
        (await api.GetJsonAsync<PagedResult<AirportDto>>("/api/airports?territory=FI&territory=SE")).TotalCount
            .Should().Be(69);

    [Fact]
    public async Task Search_Combines_A_Box_With_Other_Filters() =>
        (await api.GetJsonAsync<PagedResult<AirportDto>>("/api/airports?territory=FI&minLat=66&maxLat=90&minLon=-180&maxLon=180"))
            .Items.Select(a => a.Code).Should().Equal("ENF", "IVL", "KTT", "RVN", "SOT");

    [Fact]
    public async Task Search_Sorts_With_The_Sort_Parameter() =>
        (await api.GetJsonAsync<PagedResult<AirportDto>>("/api/airports?sort=-latitude&pageSize=1"))
            .Items.Single().Code.Should().Be("YLT");

    [Fact]
    public async Task Search_Rejects_An_Unknown_Sort_Field() =>
        (await (await api.GetAsync("/api/airports?sort=altitude")).ShouldBeValidationProblemAsync())
            .Should().Equal("sort");

    [Fact]
    public async Task Search_Rejects_Part_Of_A_Box() =>
        (await (await api.GetAsync("/api/airports?minLat=1")).ShouldBeValidationProblemAsync())
            .Should().Equal("box");

    [Fact]
    public async Task Search_Reports_A_Bad_Code_Against_Its_Parameter_And_Position() =>
        (await (await api.GetAsync("/api/airports?territory=FI&territory=FIN")).ShouldBeValidationProblemAsync())
            .Should().Equal("territory[1]");

    [Fact]
    public async Task GetByCode_Returns_Every_Airport_With_The_Code() =>
        (await api.GetJsonAsync<List<AirportDto>>("/api/airports/mnl")).Select(a => a.Name)
            .Should().BeEquivalentTo(["Ninoy Aquino International", "Malabang"]);

    [Fact]
    public async Task GetByCode_Returns_404_For_An_Unknown_Code() =>
        await (await api.GetAsync("/api/airports/zzz")).ShouldBeNotFoundProblemAsync("No airport has the code 'zzz'.");

    [Fact]
    public async Task GetByCode_Rejects_A_Code_That_Is_Not_Three_Letters() =>
        (await (await api.GetAsync("/api/airports/l1")).ShouldBeValidationProblemAsync())
            .Should().Equal("code");

    [Fact]
    public async Task Near_Returns_Distances_In_The_Requested_Unit()
    {
        var page = await api.GetJsonAsync<PagedResult<AirportWithDistanceDto>>(
            "/api/airports/near?lat=51.5074&lon=-0.1278&radius=50&unit=miles");

        page.TotalCount.Should().Be(15);
        page.Items[0].Airport.Code.Should().Be("LCY");
        page.Items[0].Distance.Should().BeApproximately(7.82, 0.01);
        page.Items.Should().OnlyContain(m => m.Unit == DistanceUnit.Miles);
    }

    [Fact]
    public async Task Near_Requires_A_Latitude() =>
        (await (await api.GetAsync("/api/airports/near?lon=1")).ShouldBeValidationProblemAsync())
            .Should().Equal("lat");

    [Fact]
    public async Task Near_Reports_Each_Problem_Against_Its_Parameter() =>
        (await (await api.GetAsync("/api/airports/near?lat=95&lon=1&unit=unknown&pageSize=900")).ShouldBeValidationProblemAsync())
            .Should().BeEquivalentTo(["lat", "unit", "pageSize"]);
}
