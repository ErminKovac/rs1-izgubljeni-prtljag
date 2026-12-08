using Market.Domain.Entities.Baggage;

namespace Market.Infrastructure.Database.Configurations.Baggage;

public sealed class FoundBaggageConfiguration : IEntityTypeConfiguration<FoundBaggageEntity>
{
    public void Configure(EntityTypeBuilder<FoundBaggageEntity> builder)
    {
        builder
            .ToTable("FoundBaggage");

        builder
            .Property(x => x.TagNumber)
            .HasMaxLength(FoundBaggageEntity.Constraints.TagNumberMaxLength);

        builder
            .Property(x => x.Color)
            .IsRequired()
            .HasMaxLength(FoundBaggageEntity.Constraints.ColorMaxLength);

        builder
            .Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(FoundBaggageEntity.Constraints.DescriptionMaxLength);

        // The list is filtered by date and sorted by it (newest first); the tag is searched when matching (#9).
        builder
            .HasIndex(x => x.FoundAtUtc);

        builder
            .HasIndex(x => x.TagNumber);

        // Restrict everywhere: an airport, flight or user that still has found baggage cannot be hard-deleted.
        // The rules for soft delete are checked in the delete handlers (see DeleteAirportCommandHandler).
        builder
            .HasOne(x => x.Airport)
            .WithMany()
            .HasForeignKey(x => x.AirportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.Flight)
            .WithMany()
            .HasForeignKey(x => x.FlightId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.RecordedBy)
            .WithMany()
            .HasForeignKey(x => x.RecordedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
