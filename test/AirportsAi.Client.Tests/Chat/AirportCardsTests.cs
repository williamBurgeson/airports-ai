using System.Text.Json;
using AirportsAi.Client.Chat;
using AirportsAi.Client.Tests.Fakes;
using AirportsAi.Contracts.Ask;
using AwesomeAssertions;

namespace AirportsAi.Client.Tests.Chat;

/// <summary>
/// Airports read out of an answer's tool calls, in the shapes the MCP tools return them.
/// </summary>
public class AirportCardsTests
{
    private const string LondonCity = """
        {"id":1,"code":"LCY","name":"London City","city":"London","territoryCode":"UK","territoryName":"United Kingdom","latitude":51.505,"longitude":0.055}
        """;

    private const string Heathrow = """
        {"id":2,"code":"LHR","name":"Heathrow","city":"London","territoryCode":"UK","territoryName":"United Kingdom","latitude":51.47,"longitude":-0.454}
        """;

    [Fact]
    public void A_Page_Of_Airports_Gives_A_Card_Each() =>
        AirportCards.From([Call("search_airports", $$"""{"items":[{{LondonCity}},{{Heathrow}}],"totalCount":2}""")])
            .Should().Equal(
                new AirportCard("LCY", "London City", "London", "United Kingdom"),
                new AirportCard("LHR", "Heathrow", "London", "United Kingdom"));

    [Fact]
    public void Airports_Measured_From_A_Point_Keep_Their_Distances()
    {
        using var british = new CultureScope("en-GB");
        var card = AirportCards.From([Call("airports_near", $$"""{"items":[{"airport":{{LondonCity}},"distance":7.82,"unit":"miles"}]}""")])
            .Should().ContainSingle().Subject;

        card.Distance.Should().Be(7.82);
        card.DistanceText.Should().Be("7.8 miles");
    }

    [Theory]
    [InlineData("kilometres", "7.8 km")]
    [InlineData("nauticalMiles", "7.8 nmi")]
    public void Distances_Are_Shown_With_A_Short_Unit(string unit, string expected)
    {
        using var british = new CultureScope("en-GB");

        new AirportCard("LCY", "London City", null, null, 7.82, unit).DistanceText.Should().Be(expected);
    }

    [Theory]
    [InlineData("fr-FR", "7,8 km")]
    [InlineData("en-GB", "7.8 km")]
    public void Distances_Are_Written_The_Way_The_User_Writes_Numbers(string culture, string expected)
    {
        using var users = new CultureScope(culture);

        new AirportCard("LCY", "London City", null, null, 7.82, "kilometres").DistanceText.Should().Be(expected);
    }

    [Fact]
    public void A_List_Of_Airports_Gives_A_Card_Each() =>
        AirportCards.From([Call("get_airport", $"[{LondonCity}]")]).Select(c => c.Code).Should().Equal("LCY");

    [Fact]
    public void Territories_Are_Not_Airports() =>
        AirportCards.From([Call("find_territories", """{"items":[{"code":"FI","name":"Finland","continentCode":"EU"}]}""")])
            .Should().BeEmpty();

    [Fact]
    public void A_Failed_Call_Gives_No_Cards() =>
        AirportCards.From([new AskToolCall("search_airports", Json("{}"), IsError: true, Json("\"territory[0]: must be 2 letters\""))])
            .Should().BeEmpty();

    [Fact]
    public void An_Airport_Found_Twice_Is_Shown_Once_With_Its_Distance()
    {
        var cards = AirportCards.From(
        [
            Call("search_airports", $$"""{"items":[{{LondonCity}}]}"""),
            Call("airports_near", $$"""{"items":[{"airport":{{LondonCity}},"distance":7.82,"unit":"miles"}]}"""),
        ]);

        cards.Should().ContainSingle().Which.Distance.Should().Be(7.82);
    }

    [Theory]
    [InlineData("London", "United Kingdom", "London, United Kingdom")]
    [InlineData(null, "United Kingdom", "United Kingdom")]
    [InlineData("", null, "")]
    public void The_Place_Joins_What_Is_Known(string? city, string? territory, string expected) =>
        new AirportCard("LCY", "London City", city, territory).Place.Should().Be(expected);

    private static AskToolCall Call(string tool, string result) => new(tool, Json("{}"), false, Json(result));

    private static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
