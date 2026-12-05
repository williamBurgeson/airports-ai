using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Infrastructure.Tests.Persistence.ReadRepositories;

public class ContinentReadRepositoryTests(ReferenceDataFixture fixture) : IClassFixture<ReferenceDataFixture>
{
    private Task<T> Use<T>(Func<IContinentReadRepository, Task<T>> use) => fixture.UseAsync(use);

    [Fact]
    public async Task GetAllAsync_Returns_Every_Continent_Sorted_By_Code() =>
        (await Use(r => r.GetAllAsync())).Items.Select(c => c.Code)
            .Should().Equal("AF", "AS", "EU", "NA", "OC", "SA");

    [Fact]
    public async Task GetAllAsync_Sorts_By_Name_Descending() =>
        (await Use(r => r.GetAllAsync([new SortKey<ContinentSortField>(ContinentSortField.Name, SortDirection.Descending)])))
            .Items.Select(c => c.Name)
            .Should().Equal("South America", "Oceania", "North America", "Europe", "Asia", "Africa");

    [Fact]
    public async Task GetAllAsync_Pages()
    {
        var result = await Use(r => r.GetAllAsync(page: new PageRequest(1, 2)));

        result.Items.Select(c => c.Code).Should().Equal("EU", "NA");
        result.TotalCount.Should().Be(6);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task GetByCodeAsync_Returns_The_Continent() =>
        (await Use(r => r.GetByCodeAsync("eu")))!.Name.Should().Be("Europe");

    [Fact]
    public async Task GetByCodeAsync_Returns_Null_For_An_Unknown_Code() =>
        (await Use(r => r.GetByCodeAsync("AN"))).Should().BeNull("there is no Antarctica in the data");

    [Fact]
    public async Task GetIntersectingAsync_Returns_Continents_Overlapping_The_Box() =>
        (await Use(r => r.GetIntersectingAsync(new GeoBox(50, 53, -1, 1)))).Select(c => c.Code)
            .Should().Equal("EU");

    [Theory]
    [InlineData(-20, -10, "AS", "OC")]
    [InlineData(60, 70, "AS", "NA")]
    public async Task GetIntersectingAsync_Tests_Both_Halves_Of_A_Box_Crossing_The_180th_Meridian(
        double minLatitude, double maxLatitude, string first, string second) =>
        (await Use(r => r.GetIntersectingAsync(new GeoBox(minLatitude, maxLatitude, 170, -170)))).Select(c => c.Code)
            .Should().Equal(first, second);
}
