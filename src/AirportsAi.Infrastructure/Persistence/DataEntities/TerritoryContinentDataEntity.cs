namespace AirportsAi.Infrastructure.Persistence.DataEntities;

/// <summary>
/// Links a territory to a continent it lies in. Some territories lie in two, for example
/// Armenia is in both Europe and Asia.
/// </summary>
public class TerritoryContinentDataEntity
{
    public required string TerritoryCode { get; set; }

    public required string ContinentCode { get; set; }

    public TerritoryDataEntity Territory { get; set; } = null!;

    public ContinentDataEntity Continent { get; set; } = null!;
}
