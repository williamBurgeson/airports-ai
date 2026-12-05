using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AwesomeAssertions;

namespace AirportsAi.Api.Tests.Endpoints;

public class TerritoriesEndpointTests(AirportsAiApiFactory api) : IClassFixture<AirportsAiApiFactory>
{
    [Fact]
    public async Task GetByCode_Returns_The_Territory_With_Its_Continents()
    {
        var armenia = await api.GetJsonAsync<TerritoryDto>("/api/territories/am");

        armenia.Name.Should().Be("Armenia");
        armenia.ContinentCodes.Should().Equal("AS", "EU");
    }

    [Fact]
    public async Task GetByCode_Returns_404_For_An_Unknown_Code() =>
        await (await api.GetAsync("/api/territories/zz")).ShouldBeNotFoundProblemAsync("No territory has the code 'zz'.");

    [Fact]
    public async Task Search_By_Parent_Territory() =>
        (await api.GetJsonAsync<PagedResult<TerritoryDto>>("/api/territories?parent=uk")).TotalCount
            .Should().Be(7);

    [Fact]
    public async Task Search_By_Part_Of_The_Name() =>
        (await api.GetJsonAsync<PagedResult<TerritoryDto>>("/api/territories?name=finl")).Items
            .Select(t => t.Code).Should().Equal("FI");
}
