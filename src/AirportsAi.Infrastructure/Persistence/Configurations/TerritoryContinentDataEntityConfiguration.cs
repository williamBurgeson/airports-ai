using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportsAi.Infrastructure.Persistence.Configurations;

public class TerritoryContinentDataEntityConfiguration : IEntityTypeConfiguration<TerritoryContinentDataEntity>
{
    public void Configure(EntityTypeBuilder<TerritoryContinentDataEntity> builder)
    {
        builder.ToTable("TerritoryContinent");
        builder.HasKey(tc => new { tc.TerritoryCode, tc.ContinentCode });

        builder.Property(tc => tc.TerritoryCode).HasMaxLength(2);
        builder.Property(tc => tc.ContinentCode).HasMaxLength(2);

        builder.HasOne(tc => tc.Territory)
            .WithMany(t => t.TerritoryContinents)
            .HasForeignKey(tc => tc.TerritoryCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(tc => tc.Continent)
            .WithMany(c => c.TerritoryContinents)
            .HasForeignKey(tc => tc.ContinentCode)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(tc => tc.ContinentCode);
    }
}
