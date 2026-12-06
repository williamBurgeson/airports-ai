using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportsAi.Infrastructure.Persistence.Configurations;

public class TerritoryDataEntityConfiguration : IEntityTypeConfiguration<TerritoryDataEntity>
{
    public void Configure(EntityTypeBuilder<TerritoryDataEntity> builder)
    {
        builder.ToTable("Territory");
        builder.HasKey(t => t.Code);

        builder.Property(t => t.Code).HasMaxLength(2);
        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.Property(t => t.SearchName).HasMaxLength(100).IsRequired();
        builder.Property(t => t.ParentTerritoryCode).HasMaxLength(2);

        builder.HasOne(t => t.ParentTerritory)
            .WithMany(t => t.ChildTerritories)
            .HasForeignKey(t => t.ParentTerritoryCode)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
