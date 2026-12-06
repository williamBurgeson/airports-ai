using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportsAi.Infrastructure.Persistence.Configurations;

public class AirportDataEntityConfiguration : IEntityTypeConfiguration<AirportDataEntity>
{
    public void Configure(EntityTypeBuilder<AirportDataEntity> builder)
    {
        builder.ToTable("Airport");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Code).HasMaxLength(3).IsRequired();
        builder.Property(a => a.Name).HasMaxLength(100).IsRequired();
        builder.Property(a => a.City).HasMaxLength(100).IsRequired();
        builder.Property(a => a.TerritoryCode).HasMaxLength(2).IsRequired();
        builder.Property(a => a.SearchName).HasMaxLength(201).IsRequired();

        // Not unique: the source data has a few codes shared by two airports.
        builder.HasIndex(a => a.Code);
        builder.HasIndex(a => new { a.Latitude, a.Longitude });

        builder.HasOne(a => a.Territory)
            .WithMany(t => t.Airports)
            .HasForeignKey(a => a.TerritoryCode)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
