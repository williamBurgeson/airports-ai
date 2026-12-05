namespace AirportsAi.Infrastructure.Persistence.DataEntities;

/// <summary>
/// A continent with the bounding box of its territories, in decimal degrees.
/// </summary>
public class ContinentDataEntity
{
    public required string Code { get; set; }

    public required string Name { get; set; }

    public double MinLatitude { get; set; }

    public double MaxLatitude { get; set; }

    public double MinLongitude { get; set; }

    public double MaxLongitude { get; set; }

    public ICollection<TerritoryContinentDataEntity> TerritoryContinents { get; set; } = new List<TerritoryContinentDataEntity>();
}
