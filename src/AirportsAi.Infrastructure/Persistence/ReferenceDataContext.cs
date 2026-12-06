using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;

namespace AirportsAi.Infrastructure.Persistence;

/// <summary>
/// The airport reference data: airports, territories, continents and the links between
/// territories and continents. Held in an in-memory SQLite database, built and seeded at startup.
/// </summary>
public class ReferenceDataContext(DbContextOptions<ReferenceDataContext> options) : DbContext(options)
{
    public DbSet<AirportDataEntity> Airports => Set<AirportDataEntity>();

    public DbSet<TerritoryDataEntity> Territories => Set<TerritoryDataEntity>();

    public DbSet<ContinentDataEntity> Continents => Set<ContinentDataEntity>();

    public DbSet<TerritoryContinentDataEntity> TerritoryContinents => Set<TerritoryContinentDataEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReferenceDataContext).Assembly);
}
