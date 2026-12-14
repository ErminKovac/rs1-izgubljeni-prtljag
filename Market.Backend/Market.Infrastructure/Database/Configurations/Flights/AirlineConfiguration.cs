using System.Globalization;
using Market.Domain.Entities.Flights;

namespace Market.Infrastructure.Database.Configurations.Flights;

public sealed class AirlineConfiguration : IEntityTypeConfiguration<AirlineEntity>
{
    public void Configure(EntityTypeBuilder<AirlineEntity> builder)
    {
        // Check constraints: the last guard in the database, the same limits as the validators (issue #3).
        builder
            .ToTable("Airlines", t =>
            {
                // SQL text is always written with the invariant culture: with bs-BA a decimal like 1.5 would become "1,5"
                // and break the SQL (the app culture is bs-BA since #30).
                t.HasCheckConstraint("CK_Airlines_MaxCompensationAmount", string.Create(CultureInfo.InvariantCulture,
                    $"[MaxCompensationAmount] > 0 AND [MaxCompensationAmount] <= {AirlineEntity.Constraints.MaxCompensationAmountLimit}"));
                t.HasCheckConstraint("CK_Airlines_SearchPeriodDays", string.Create(CultureInfo.InvariantCulture,
                    $"[SearchPeriodDays] BETWEEN {AirlineEntity.Constraints.SearchPeriodDaysMin} AND {AirlineEntity.Constraints.SearchPeriodDaysMax}"));
            });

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
