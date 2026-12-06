using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AwesomeAssertions;

namespace AirportsAi.Api.Tests.Endpoints;

public class ContinentsEndpointTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task List_Returns_Every_Continent() =>
        (await api.GetJsonAsync<PagedResult<ContinentDto>>("/api/continents")).Items.Select(c => c.Code)
            .Should().Equal("AF", "AS", "EU", "NA", "OC", "SA");

    [Fact]
    public async Task List_Sorts_With_The_Sort_Parameter() =>
        (await api.GetJsonAsync<PagedResult<ContinentDto>>("/api/continents?sort=-name")).Items[0].Name
            .Should().Be("South America");

    [Fact]
    public async Task GetByCode_Returns_The_Continent() =>
        (await api.GetJsonAsync<ContinentDto>("/api/continents/eu")).Name.Should().Be("Europe");

    [Fact]
    public async Task GetByCode_Returns_404_For_An_Unknown_Code() =>
        await (await api.GetAsync("/api/continents/an")).ShouldBeNotFoundProblemAsync("No continent has the code 'an'.");

    [Fact]
    public async Task Intersecting_Handles_A_Box_Crossing_The_180th_Meridian() =>
        (await api.GetJsonAsync<List<ContinentDto>>("/api/continents/intersecting?minLat=-20&maxLat=-10&minLon=170&maxLon=-170"))
            .Select(c => c.Code).Should().Equal("AS", "OC");

    [Fact]
    public async Task Intersecting_Requires_All_Four_Edges() =>
        (await (await api.GetAsync("/api/continents/intersecting?minLat=1")).ShouldBeValidationProblemAsync())
            .Should().BeEquivalentTo(["maxLat", "minLon", "maxLon"]);
}
