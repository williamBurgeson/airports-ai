using System.Text.Json;
using System.Text.Json.Serialization;
using AirportsAi.Infrastructure.Persistence.DataEntities;

namespace AirportsAi.Infrastructure.Persistence.Seeding;

/// <summary>
/// Fills an empty reference data database from the JSON files embedded in this assembly.
/// </summary>
public static class ReferenceDataSeeder
{
    private const string ResourcePrefix = "AirportsAi.Infrastructure.Persistence.ReferenceData.";

    public static void Seed(ReferenceDataContext context)
    {
        if (context.Continents.Any())
        {
            return;
        }

        var continents = Read<ContinentJson>("continents.json");
        var territories = Read<TerritoryJson>("territories.json");
        var airports = Read<AirportJson>("airports.json");

        context.Continents.AddRange(continents.Select(c => new ContinentDataEntity
        {
            Code = c.Code,
            Name = c.Name,
            MinLatitude = c.MinLat,
            MaxLatitude = c.MaxLat,
            MinLongitude = c.MinLon,
            MaxLongitude = c.MaxLon,
        }));

        context.Territories.AddRange(territories.Select(t => new TerritoryDataEntity
        {
            Code = t.Code,
            Name = t.Name,
            SearchName = SearchText.Normalise(t.Name),
            ParentTerritoryCode = t.ParentTerritory,
        }));

        context.TerritoryContinents.AddRange(territories.SelectMany(t => t.Continents.Select(continentCode => new TerritoryContinentDataEntity
        {
            TerritoryCode = t.Code,
            ContinentCode = continentCode,
        })));

        context.Airports.AddRange(airports.Select(a => new AirportDataEntity
        {
            Code = a.Code,
            Name = a.Name,
            City = a.City,
            SearchName = SearchText.Normalise($"{a.Name} {a.City}"),
            TerritoryCode = a.Country,
            Latitude = a.LatDecimal,
            Longitude = a.LonDecimal,
        }));

        context.SaveChanges();
    }

    private static List<T> Read<T>(string fileName)
    {
        var resourceName = ResourcePrefix + fileName;
        using var stream = typeof(ReferenceDataSeeder).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded reference data '{resourceName}' was not found.");

        return JsonSerializer.Deserialize<List<T>>(stream)
            ?? throw new InvalidOperationException($"Embedded reference data '{resourceName}' is empty.");
    }

    // The shapes of the JSON files, which keep the field names of the source data.

    private sealed record ContinentJson(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("minLat")] double MinLat,
        [property: JsonPropertyName("maxLat")] double MaxLat,
        [property: JsonPropertyName("minLon")] double MinLon,
        [property: JsonPropertyName("maxLon")] double MaxLon);

    private sealed record TerritoryJson(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("continents")] List<string> Continents,
        [property: JsonPropertyName("parent-territory")] string? ParentTerritory);

    private sealed record AirportJson(
        [property: JsonPropertyName("code")] string Code,
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("city")] string City,
        [property: JsonPropertyName("country")] string Country,
        [property: JsonPropertyName("lat_decimal")] double LatDecimal,
        [property: JsonPropertyName("lon_decimal")] double LonDecimal);
}
