namespace AirportsAi.Infrastructure.Persistence.DataEntities;

public class AirportDataEntity
{
    // Surrogate key: the source data has a few airport codes shared by two different airports.
    public int Id { get; set; }

    public required string Code { get; set; }

    public required string Name { get; set; }

    public required string City { get; set; }

    public required string TerritoryCode { get; set; }

    /// <summary>
    /// The name and city lower-cased without accents, for name searches.
    /// </summary>
    public required string SearchName { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }

    public TerritoryDataEntity Territory { get; set; } = null!;
}
