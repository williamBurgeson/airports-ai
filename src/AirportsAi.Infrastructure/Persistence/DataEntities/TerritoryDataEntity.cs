namespace AirportsAi.Infrastructure.Persistence.DataEntities;

/// <summary>
/// A country or territory. Dependent territories carry the code of the territory they belong
/// to, for example Anguilla belongs to the UK.
/// </summary>
public class TerritoryDataEntity
{
    public required string Code { get; set; }

    public required string Name { get; set; }

    /// <summary>
    /// The name lower-cased without accents, for name searches.
    /// </summary>
    public required string SearchName { get; set; }

    public string? ParentTerritoryCode { get; set; }

    public TerritoryDataEntity? ParentTerritory { get; set; }

    public ICollection<TerritoryDataEntity> ChildTerritories { get; set; } = new List<TerritoryDataEntity>();

    public ICollection<AirportDataEntity> Airports { get; set; } = new List<AirportDataEntity>();

    public ICollection<TerritoryContinentDataEntity> TerritoryContinents { get; set; } = new List<TerritoryContinentDataEntity>();
}
