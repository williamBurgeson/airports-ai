using AwesomeAssertions;

namespace AirportsAi.Infrastructure.Tests.Persistence;

public class ReferenceDataSeedingTests(ReferenceDataFixture fixture) : IClassFixture<ReferenceDataFixture>
{
    [Fact]
    public void Seeding_Loads_All_Airports() =>
        fixture.Query(context => context.Airports.Count())
            .Should().Be(2948);

    [Fact]
    public void Seeding_Loads_All_Territories() =>
        fixture.Query(context => context.Territories.Count())
            .Should().Be(213);

    [Fact]
    public void Seeding_Loads_All_Continents() =>
        fixture.Query(context => context.Continents.Select(c => c.Code).ToList())
            .Should().BeEquivalentTo(["AF", "AS", "EU", "NA", "OC", "SA"]);

    [Fact]
    public void Seeding_Links_Each_Territory_To_Every_Continent_It_Lies_In()
    {
        fixture.Query(context => context.TerritoryContinents.Count())
            .Should().Be(254);

        fixture.Query(context => context.TerritoryContinents
                .Where(tc => tc.TerritoryCode == "AM")
                .Select(tc => tc.ContinentCode)
                .ToList())
            .Should().BeEquivalentTo(["EU", "AS"], "Armenia lies in both Europe and Asia");
    }

    [Fact]
    public void Seeding_Reads_The_Parent_Territory()
    {
        fixture.Query(context => context.Territories.Count(t => t.ParentTerritoryCode != null))
            .Should().Be(28);

        fixture.Query(context => context.Territories.Single(t => t.Code == "AI").ParentTerritoryCode)
            .Should().Be("UK", "Anguilla belongs to the UK");
    }

    [Fact]
    public void Seeding_Keeps_Both_Airports_That_Share_A_Code()
    {
        var sharedCodes = fixture.Query(context => context.Airports
            .GroupBy(a => a.Code)
            .Where(g => g.Count() > 1)
            .Select(g => new { Code = g.Key, Airports = g.Count() })
            .ToList());

        sharedCodes.Should().HaveCount(14);
        sharedCodes.Should().OnlyContain(s => s.Airports == 2);

        fixture.Query(context => context.Airports
                .Where(a => a.Code == "MNL")
                .Select(a => a.Name)
                .ToList())
            .Should().BeEquivalentTo(["Ninoy Aquino International", "Malabang"]);
    }

    [Fact]
    public void Seeding_Keeps_Airport_Details_And_Coordinates()
    {
        var alert = fixture.Query(context => context.Airports.Single(a => a.Code == "YLT"));

        alert.Name.Should().Be("Alert");
        alert.City.Should().Be("Alert");
        alert.TerritoryCode.Should().Be("CA");
        alert.Latitude.Should().Be(82.518);
        alert.Longitude.Should().Be(-62.281);
    }

    [Fact]
    public void Seeding_Gives_Every_Airport_A_Known_Territory() =>
        fixture.Query(context => context.Airports
                .Count(a => !context.Territories.Any(t => t.Code == a.TerritoryCode)))
            .Should().Be(0);

    [Fact]
    public void Seeding_Gives_Every_Parent_Territory_A_Known_Territory() =>
        fixture.Query(context => context.Territories
                .Count(t => t.ParentTerritoryCode != null && !context.Territories.Any(p => p.Code == t.ParentTerritoryCode)))
            .Should().Be(0);

    [Fact]
    public void Initialising_Again_Does_Not_Seed_Twice()
    {
        fixture.InitialiseAgain();

        fixture.Query(context => context.Airports.Count())
            .Should().Be(2948);
    }
}
