using AirportsAi.Application.Paging;
using AirportsAi.Application.Queries;
using AirportsAi.Application.ReadRepositories;
using AirportsAi.Application.Sorting;
using AirportsAi.Domain.Geography;
using AwesomeAssertions;

namespace AirportsAi.Application.Tests.Queries;

public class QueryValidatorTests
{
    private static readonly GeoPoint London = new(51.5074, -0.1278);

    [Theory]
    [InlineData("LHR")]
    [InlineData(" lhr ")]
    public void An_Airport_Code_Of_Three_Letters_Is_Valid(string code) =>
        new GetAirportsByCodeQueryValidator().Validate(new GetAirportsByCodeQuery(code)).IsValid.Should().BeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("LH")]
    [InlineData("LHRX")]
    [InlineData("L1R")]
    public void An_Airport_Code_That_Is_Not_Three_Letters_Is_Rejected(string code) =>
        new GetAirportsByCodeQueryValidator().Validate(new GetAirportsByCodeQuery(code)).IsValid.Should().BeFalse();

    [Fact]
    public void A_Territory_Code_Must_Have_Two_Letters() =>
        new GetTerritoryQueryValidator().Validate(new GetTerritoryQuery("FIN")).IsValid.Should().BeFalse();

    [Fact]
    public void A_Continent_Code_Must_Have_Two_Letters() =>
        new GetContinentQueryValidator().Validate(new GetContinentQuery("EUR")).IsValid.Should().BeFalse();

    [Fact]
    public void A_Search_Reports_A_Bad_Code_In_A_List_Against_Its_Position()
    {
        var query = new SearchAirportsQuery(new AirportSearchCriteria { TerritoryCodes = ["FI", "FIN"] });

        new SearchAirportsQueryValidator().Validate(query).Errors
            .Should().ContainSingle(e => e.PropertyName == "Criteria.TerritoryCodes[1]");
    }

    [Fact]
    public void A_Search_Reports_A_Bad_Box_Against_The_Box()
    {
        var query = new SearchAirportsQuery(new AirportSearchCriteria { Box = new GeoBox(60, 40, 0, 10) });

        new SearchAirportsQueryValidator().Validate(query).Errors
            .Should().ContainSingle(e => e.PropertyName == "Criteria.Box.MaxLatitude");
    }

    [Fact]
    public void A_Search_Rejects_An_Unknown_Sort_Field()
    {
        var query = new SearchAirportsQuery(
            AirportSearchCriteria.None,
            [new SortKey<AirportSortField>((AirportSortField)99)]);

        new SearchAirportsQueryValidator().Validate(query).IsValid.Should().BeFalse();
    }

    [Fact]
    public void A_Search_Rejects_A_Page_That_Is_Too_Big() =>
        new SearchAirportsQueryValidator()
            .Validate(new SearchAirportsQuery(AirportSearchCriteria.None, Page: new PageRequest(0, PageRequest.MaxPageSize + 1)))
            .Errors.Should().ContainSingle(e => e.PropertyName == "Page.PageSize");

    [Fact]
    public void A_Search_Rejects_A_Name_That_Is_Too_Long() =>
        new SearchTerritoriesQueryValidator()
            .Validate(new SearchTerritoriesQuery(new TerritorySearchCriteria { NameContains = new string('a', 101) }))
            .IsValid.Should().BeFalse();

    [Fact]
    public void A_Near_Search_Without_A_Radius_Is_Valid() =>
        new SearchAirportsNearQueryValidator()
            .Validate(new SearchAirportsNearQuery(London, null, DistanceUnit.Miles, AirportSearchCriteria.None))
            .IsValid.Should().BeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void A_Near_Search_Rejects_A_Radius_That_Is_Not_Positive(double radius) =>
        new SearchAirportsNearQueryValidator()
            .Validate(new SearchAirportsNearQuery(London, radius, DistanceUnit.Miles, AirportSearchCriteria.None))
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(SearchAirportsNearQuery.Radius));

    [Fact]
    public void A_Near_Search_Rejects_An_Unknown_Unit() =>
        new SearchAirportsNearQueryValidator()
            .Validate(new SearchAirportsNearQuery(London, 50, DistanceUnit.Unknown, AirportSearchCriteria.None))
            .Errors.Should().ContainSingle(e => e.PropertyName == nameof(SearchAirportsNearQuery.Unit));

    [Fact]
    public void A_Near_Search_Rejects_A_Centre_Off_The_Map() =>
        new SearchAirportsNearQueryValidator()
            .Validate(new SearchAirportsNearQuery(new GeoPoint(91, 0), 50, DistanceUnit.Miles, AirportSearchCriteria.None))
            .Errors.Should().ContainSingle(e => e.PropertyName == "Centre.Latitude");
}
