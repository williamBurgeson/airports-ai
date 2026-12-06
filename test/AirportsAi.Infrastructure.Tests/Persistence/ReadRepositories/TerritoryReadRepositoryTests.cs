using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AwesomeAssertions;

namespace AirportsAi.Infrastructure.Tests.Persistence.ReadRepositories;

public class TerritoryReadRepositoryTests(ReferenceDataFixture fixture) : IClassFixture<ReferenceDataFixture>
{
    private Task<T> Use<T>(Func<ITerritoryReadRepository, Task<T>> use) => fixture.UseAsync(use);

    [Fact]
    public async Task GetByCodeAsync_Returns_The_Territory_With_Its_Continents()
    {
        var armenia = await Use(r => r.GetByCodeAsync("am"));

        armenia.Should().NotBeNull();
        armenia!.Name.Should().Be("Armenia");
        armenia.ContinentCodes.Should().Equal("AS", "EU");
    }

    [Fact]
    public async Task GetByCodeAsync_Returns_The_Parent_Territory() =>
        (await Use(r => r.GetByCodeAsync("AI")))!.ParentTerritoryCode.Should().Be("UK");

    [Fact]
    public async Task GetByCodeAsync_Returns_Null_For_An_Unknown_Code() =>
        (await Use(r => r.GetByCodeAsync("ZZ"))).Should().BeNull();

    [Fact]
    public async Task SearchAsync_By_Name_Finds_Part_Of_The_Name() =>
        (await Use(r => r.SearchAsync(new TerritorySearchCriteria { NameContains = "FINL" }))).Items
            .Select(t => t.Code).Should().Equal("FI");

    [Fact]
    public async Task SearchAsync_By_Continent() =>
        (await Use(r => r.SearchAsync(new TerritorySearchCriteria { ContinentCodes = ["EU"] }))).TotalCount
            .Should().Be(44);

    [Fact]
    public async Task SearchAsync_By_Parent_Territory() =>
        (await Use(r => r.SearchAsync(new TerritorySearchCriteria { ParentTerritoryCode = "uk" }))).TotalCount
            .Should().Be(7);

    [Fact]
    public async Task SearchAsync_Treats_Empty_Lists_As_No_Filter() =>
        (await Use(r => r.SearchAsync(new TerritorySearchCriteria { TerritoryCodes = [], ContinentCodes = [] })))
            .TotalCount.Should().Be(213);

    [Fact]
    public async Task SearchAsync_Sorts_By_Code_By_Default() =>
        (await Use(r => r.SearchAsync(TerritorySearchCriteria.None))).Items
            .Select(t => t.Code).Should().BeInAscendingOrder(StringComparer.Ordinal);

    [Fact]
    public async Task SearchAsync_Sorts_By_Name() =>
        (await Use(r => r.SearchAsync(
            TerritorySearchCriteria.None,
            [new SortKey<TerritorySortField>(TerritorySortField.Name)]))).Items
            .Take(3).Select(t => t.Code).Should().Equal("AF", "AL", "DZ");
}
