using Market.Domain.Entities.Flights;

namespace Market.Infrastructure.Database.Configurations.Flights;

public sealed class FlightConfiguration : IEntityTypeConfiguration<FlightEntity>
{
    public void Configure(EntityTypeBuilder<FlightEntity> builder)
    {
        builder
            .ToTable("Flights", t =>
            {
                // Last guard in the database for the two rules of issue #4
                // (the validator checks them first and returns a readable 400).
                t.HasCheckConstraint("CK_Flights_DifferentAirports", "[DepartureAirportId] <> [ArrivalAirportId]");
                t.HasCheckConstraint("CK_Flights_ArrivalAfterDeparture", "[ArrivalTimeUtc] > [DepartureTimeUtc]");
            });

        builder
            .Property(x => x.FlightNumber)
            .IsRequired()
            .HasMaxLength(FlightEntity.Constraints.FlightNumberMaxLength);

        // The list is filtered by flight number and by departure time, so both are indexed.
        builder
            .HasIndex(x => new { x.FlightNumber, x.DepartureTimeUtc });

        builder
            .HasIndex(x => x.DepartureTimeUtc);

        // Restrict everywhere: an airline or an airport that still has flights cannot be hard-deleted
        // (the same rule is checked in the delete handlers, because soft delete is an UPDATE).
        builder
            .HasOne(x => x.Airline)
            .WithMany(x => x.Flights)
            .HasForeignKey(x => x.AirlineId)
            .OnDelete(DeleteBehavior.Restrict);

        // An airport has two kinds of flights (departures and arrivals), so the airport has no
        // navigation collection here: two collections would make the model harder to read and are not needed.
        builder
            .HasOne(x => x.DepartureAirport)
            .WithMany()
            .HasForeignKey(x => x.DepartureAirportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.ArrivalAirport)
            .WithMany()
            .HasForeignKey(x => x.ArrivalAirportId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
