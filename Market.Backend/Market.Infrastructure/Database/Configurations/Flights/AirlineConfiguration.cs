using Market.Domain.Entities.Flights;

namespace Market.Infrastructure.Database.Configurations.Flights;

public sealed class AirlineConfiguration : IEntityTypeConfiguration<AirlineEntity>
{
    public void Configure(EntityTypeBuilder<AirlineEntity> builder)
    {
        builder
            .ToTable("Airlines");

        builder
            .Property(x => x.IataCode)
            .IsRequired()
            .HasMaxLength(AirlineEntity.Constraints.IataCodeLength)
            .IsFixedLength();

        builder
            .Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(AirlineEntity.Constraints.NameMaxLength);

        // The IATA designator identifies an airline, so it is unique (among non-deleted airlines).
        builder
            .HasIndex(x => x.IataCode)
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");
    }
}
