using AirportsAi.Infrastructure.Persistence.DataEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirportsAi.Infrastructure.Persistence.Configurations;

public class ContinentDataEntityConfiguration : IEntityTypeConfiguration<ContinentDataEntity>
{
    public void Configure(EntityTypeBuilder<ContinentDataEntity> builder)
    {
        builder.ToTable("Continent");
        builder.HasKey(c => c.Code);

        builder.Property(c => c.Code).HasMaxLength(2);
        builder.Property(c => c.Name).HasMaxLength(50).IsRequired();
    }
}
