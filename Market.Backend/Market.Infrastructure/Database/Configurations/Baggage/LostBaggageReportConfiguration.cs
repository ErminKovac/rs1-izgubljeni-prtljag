using Market.Domain.Entities.Baggage;

namespace Market.Infrastructure.Database.Configurations.Baggage;

public sealed class LostBaggageReportConfiguration : IEntityTypeConfiguration<LostBaggageReportEntity>
{
    public void Configure(EntityTypeBuilder<LostBaggageReportEntity> builder)
    {
        builder
            .ToTable("LostBaggageReports", t =>
            {
                // last line of defence if someone writes an unknown status number directly to the database
                t.HasCheckConstraint("CK_LostBaggageReports_Status", "[Status] BETWEEN 1 AND 7");
            });

        builder
            .Property(x => x.TagNumber)
            .HasMaxLength(BaggageTag.MaxLength);

        builder
            .Property(x => x.Color)
            .IsRequired()
            .HasMaxLength(LostBaggageReportEntity.Constraints.ColorMaxLength);

        builder
            .Property(x => x.Description)
            .IsRequired()
            .HasMaxLength(LostBaggageReportEntity.Constraints.DescriptionMaxLength);

        // "My reports" (#7) lists one passenger's reports, newest first; staff filter by status;
        // matching (#9) searches by tag.
        builder
            .HasIndex(x => new { x.PassengerId, x.ReportedAtUtc });

        builder
            .HasIndex(x => x.Status);

        builder
            .HasIndex(x => x.TagNumber);

        // Restrict: a flight or user that still has reports cannot be hard-deleted
        // (soft delete of a flight is checked in DeleteFlightCommandHandler).
        builder
            .HasOne(x => x.Passenger)
            .WithMany()
            .HasForeignKey(x => x.PassengerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.Flight)
            .WithMany()
            .HasForeignKey(x => x.FlightId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
