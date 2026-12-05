using AirportsAi.Application.Paging;
using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;
using AwesomeAssertions;
using NSubstitute;

namespace AirportsAi.Application.Tests.Queries;

public class QueryHandlerTests
{
    private static readonly AirportDto Heathrow = new(1, "LHR", "Heathrow", "London", "UK", "United Kingdom", 51.477, -0.461);
    private static readonly TerritoryDto Finland = new("FI", "Finland", null, ["EU"]);
    private static readonly ContinentDto Europe = new("EU", "Europe", 34.8, 81.8, -31.3, 69.0);

    private readonly IAirportReadRepository _airports = Substitute.For<IAirportReadRepository>();
    private readonly ITerritoryReadRepository _territories = Substitute.For<ITerritoryReadRepository>();
    private readonly IContinentReadRepository _continents = Substitute.For<IContinentReadRepository>();

    [Fact]
    public async Task GetAirportsByCode_Returns_The_Airports_Found()
    {
        _airports.GetByCodeAsync("LHR", Arg.Any<CancellationToken>()).Returns([Heathrow]);

        var result = await new GetAirportsByCodeQueryHandler(_airports).Handle(new GetAirportsByCodeQuery("LHR"), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(Heathrow);
    }

    [Fact]
    public async Task GetAirportsByCode_Succeeds_With_An_Empty_List_When_None_Has_The_Code()
    {
        _airports.GetByCodeAsync("ZZZ", Arg.Any<CancellationToken>()).Returns([]);

        var result = await new GetAirportsByCodeQueryHandler(_airports).Handle(new GetAirportsByCodeQuery("ZZZ"), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task GetTerritory_Succeeds_With_Null_For_An_Unknown_Code()
    {
        _territories.GetByCodeAsync("ZZ", Arg.Any<CancellationToken>()).Returns((TerritoryDto?)null);

        var result = await new GetTerritoryQueryHandler(_territories).Handle(new GetTerritoryQuery("ZZ"), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task GetTerritory_Returns_The_Territory()
    {
        _territories.GetByCodeAsync("FI", Arg.Any<CancellationToken>()).Returns(Finland);

        var result = await new GetTerritoryQueryHandler(_territories).Handle(new GetTerritoryQuery("FI"), TestContext.Current.CancellationToken);

        result.Value.Should().Be(Finland);
    }

    [Fact]
    public async Task GetContinent_Succeeds_With_Null_For_An_Unknown_Code()
    {
        _continents.GetByCodeAsync("AN", Arg.Any<CancellationToken>()).Returns((ContinentDto?)null);

        var result = await new GetContinentQueryHandler(_continents).Handle(new GetContinentQuery("AN"), TestContext.Current.CancellationToken);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeNull();
    }

    [Fact]
    public async Task SearchAirports_Passes_The_Criteria_Sort_And_Page_To_The_Repository()
    {
        var criteria = new AirportSearchCriteria { TerritoryCodes = ["FI"] };
        IReadOnlyList<SortKey<AirportSortField>> sort = [new(AirportSortField.Name)];
        var page = new PageRequest(1, 10);
        var found = new PagedResult<AirportDto>([Heathrow], 11, 1, 10);
        _airports.SearchAsync(criteria, sort, page, Arg.Any<CancellationToken>()).Returns(found);

        var result = await new SearchAirportsQueryHandler(_airports)
            .Handle(new SearchAirportsQuery(criteria, sort, page), TestContext.Current.CancellationToken);

        result.Value.Should().BeSameAs(found);
    }

    [Fact]
    public async Task SearchAirportsNear_Passes_The_Centre_Radius_And_Unit_To_The_Repository()
    {
        var centre = new GeoPoint(51.5, -0.1);
        var found = new PagedResult<AirportWithDistanceDto>([new(Heathrow, 14.5, DistanceUnit.Miles)], 1, 0, 50);
        _airports.SearchNearAsync(centre, 50, DistanceUnit.Miles, AirportSearchCriteria.None, null, Arg.Any<CancellationToken>())
            .Returns(found);

        var result = await new SearchAirportsNearQueryHandler(_airports)
            .Handle(new SearchAirportsNearQuery(centre, 50, DistanceUnit.Miles, AirportSearchCriteria.None), TestContext.Current.CancellationToken);

        result.Value.Should().BeSameAs(found);
    }

    [Fact]
    public async Task GetIntersectingContinents_Returns_The_Continents_Found()
    {
        var box = new GeoBox(50, 53, -1, 1);
        _continents.GetIntersectingAsync(box, Arg.Any<CancellationToken>()).Returns([Europe]);

        var result = await new GetIntersectingContinentsQueryHandler(_continents)
            .Handle(new GetIntersectingContinentsQuery(box), TestContext.Current.CancellationToken);

        result.Value.Should().Equal(Europe);
    }
}
