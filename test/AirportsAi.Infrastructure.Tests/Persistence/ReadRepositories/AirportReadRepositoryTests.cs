using AirportsAi.Application.Paging;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Infrastructure.Tests.Persistence.ReadRepositories;

public class AirportReadRepositoryTests(ReferenceDataFixture fixture) : IClassFixture<ReferenceDataFixture>
{
    private static readonly GeoPoint CentralLondon = new(51.5074, -0.1278);
    private static readonly GeoPoint Suva = new(-18.1416, 178.4419);

    private Task<T> Use<T>(Func<IAirportReadRepository, Task<T>> use) => fixture.UseAsync(use);

    [Fact]
    public async Task GetByCodeAsync_Returns_Both_Airports_Sharing_A_Code()
    {
        var airports = await Use(r => r.GetByCodeAsync("mnl"));

        airports.Select(a => a.Name).Should().BeEquivalentTo(["Ninoy Aquino International", "Malabang"]);
    }

    [Fact]
    public async Task GetByCodeAsync_Returns_Nothing_For_An_Unknown_Code() =>
        (await Use(r => r.GetByCodeAsync("ZZZ"))).Should().BeEmpty();

    [Fact]
    public async Task SearchAsync_By_Territory_Includes_The_Territory_Name()
    {
        var result = await Use(r => r.SearchAsync(new AirportSearchCriteria { TerritoryCodes = ["FI"] }));

        result.TotalCount.Should().Be(27);
        result.Items.Should().OnlyContain(a => a.TerritoryCode == "FI" && a.TerritoryName == "Finland");
    }

    [Fact]
    public async Task SearchAsync_By_Continent_Goes_Through_The_Territories() =>
        (await Use(r => r.SearchAsync(new AirportSearchCriteria { ContinentCodes = ["EU"] }))).TotalCount
            .Should().Be(731);

    [Fact]
    public async Task SearchAsync_Requires_Every_Filter_To_Match()
    {
        var arcticFinland = new AirportSearchCriteria
        {
            TerritoryCodes = ["FI"],
            Box = new GeoBox(66, 90, -180, 180),
        };

        var result = await Use(r => r.SearchAsync(arcticFinland));

        result.Items.Select(a => a.Code).Should().Equal("ENF", "IVL", "KTT", "RVN", "SOT");
    }

    [Fact]
    public async Task SearchAsync_Treats_Empty_Lists_As_No_Filter()
    {
        var criteria = new AirportSearchCriteria { AirportCodes = [], TerritoryCodes = [], ContinentCodes = [] };

        (await Use(r => r.SearchAsync(criteria))).TotalCount.Should().Be(2948);
    }

    [Theory]
    [InlineData("São Paulo")]
    [InlineData("SAO PAULO")]
    public async Task SearchAsync_By_Name_Ignores_Case_And_Accents(string name)
    {
        var result = await Use(r => r.SearchAsync(new AirportSearchCriteria { NameContains = name }));

        result.Items.Select(a => a.Code).Should().BeEquivalentTo(["GRU", "CGH"]);
    }

    [Fact]
    public async Task SearchAsync_By_Name_Matches_The_Airport_Name_As_Well_As_The_City() =>
        (await Use(r => r.SearchAsync(new AirportSearchCriteria { NameContains = "heathrow" }))).Items
            .Select(a => a.Code).Should().Equal("LHR");

    [Fact]
    public async Task SearchAsync_Finds_Airports_In_A_Box_Crossing_The_180th_Meridian()
    {
        var pacific = new AirportSearchCriteria { Box = new GeoBox(-60, 60, 170, -170) };

        var result = await Use(r => r.SearchAsync(pacific, page: new PageRequest(0, PageRequest.MaxPageSize)));

        result.TotalCount.Should().Be(44);
        result.Items.Should().Contain(a => a.Longitude > 0).And.Contain(a => a.Longitude < 0);
    }

    [Fact]
    public async Task SearchAsync_Sorts_By_The_Requested_Field()
    {
        var result = await Use(r => r.SearchAsync(
            AirportSearchCriteria.None,
            [new SortKey<AirportSortField>(AirportSortField.Latitude, SortDirection.Descending)]));

        result.Items[0].Code.Should().Be("YLT", "Alert is the most northerly airport");
    }

    [Fact]
    public async Task SearchAsync_Sorts_By_Several_Fields_In_Turn()
    {
        var result = await Use(r => r.SearchAsync(
            AirportSearchCriteria.None,
            [
                new SortKey<AirportSortField>(AirportSortField.TerritoryName),
                new SortKey<AirportSortField>(AirportSortField.Name, SortDirection.Descending),
            ]));

        result.Items.Take(3).Select(a => a.Code).Should().Equal("MZR", "MMZ", "UND");
    }

    [Fact]
    public async Task SearchAsync_Counts_Every_Match_Not_Just_The_Page()
    {
        var result = await Use(r => r.SearchAsync(
            new AirportSearchCriteria { TerritoryCodes = ["FI"] },
            page: new PageRequest(PageIndex: 2, PageSize: 10)));

        result.Items.Should().HaveCount(7);
        result.TotalCount.Should().Be(27);
        result.PageNumber.Should().Be(3);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task SearchAsync_Pages_Do_Not_Overlap_Or_Miss_Airports()
    {
        var finland = new AirportSearchCriteria { TerritoryCodes = ["FI"] };
        var ids = new List<int>();

        for (var pageIndex = 0; pageIndex < 3; pageIndex++)
        {
            var page = await Use(r => r.SearchAsync(finland, page: new PageRequest(pageIndex, 10)));
            ids.AddRange(page.Items.Select(a => a.Id));
        }

        ids.Should().HaveCount(27).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task SearchNearAsync_With_A_Radius_Returns_Airports_Within_It_Nearest_First()
    {
        var result = await Use(r => r.SearchNearAsync(CentralLondon, 50, DistanceUnit.Miles, AirportSearchCriteria.None));

        result.Items.Select(m => m.Airport.Code).Should().Equal(
            "LCY", "NHT", "BQH", "LHR", "HTF", "LGW", "LTN", "STN", "FAB", "BBS", "SEN", "ODH", "QLA", "ESH", "CBG");
        result.TotalCount.Should().Be(15);
        result.Items[0].Distance.Should().BeApproximately(7.8, 0.05);
        result.Items.Should().OnlyContain(m => m.Unit == DistanceUnit.Miles && m.Distance <= 50);
    }

    [Fact]
    public async Task SearchNearAsync_Without_A_Radius_Returns_The_Nearest_Of_All()
    {
        var result = await Use(r => r.SearchNearAsync(
            CentralLondon, null, DistanceUnit.Kilometres, AirportSearchCriteria.None, new PageRequest(0, 5)));

        result.Items.Select(m => m.Airport.Code).Should().Equal("LCY", "NHT", "BQH", "LHR", "HTF");
        result.TotalCount.Should().Be(2948);
    }

    [Fact]
    public async Task SearchNearAsync_Without_A_Radius_Pages_On_From_The_Nearest() =>
        (await Use(r => r.SearchNearAsync(
            CentralLondon, null, DistanceUnit.Kilometres, AirportSearchCriteria.None, new PageRequest(1, 5))))
        .Items[0].Airport.Code.Should().Be("LGW");

    [Fact]
    public async Task SearchNearAsync_Applies_The_Other_Filters()
    {
        var result = await Use(r => r.SearchNearAsync(
            CentralLondon,
            null,
            DistanceUnit.Kilometres,
            new AirportSearchCriteria { TerritoryCodes = ["FR"] },
            new PageRequest(0, 3)));

        result.Items.Select(m => m.Airport.Code).Should().Equal("CQF", "LTQ", "LEH");
    }

    [Fact]
    public async Task SearchNearAsync_Reaches_Across_The_180th_Meridian()
    {
        var result = await Use(r => r.SearchNearAsync(Suva, 1500, DistanceUnit.Kilometres, AirportSearchCriteria.None));

        result.TotalCount.Should().Be(19);
        result.Items.Should().Contain(m => m.Airport.Code == "TBU", "Tonga lies just east of the 180th meridian");
    }
}
