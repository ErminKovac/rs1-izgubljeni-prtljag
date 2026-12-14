using Market.Domain.Entities.Baggage;

namespace Market.Infrastructure.Database.Configurations.Baggage;

public sealed class BaggageMatchConfiguration : IEntityTypeConfiguration<BaggageMatchEntity>
{
    public void Configure(EntityTypeBuilder<BaggageMatchEntity> builder)
    {
        builder
            .ToTable("BaggageMatches", t =>
            {
                t.HasCheckConstraint("CK_BaggageMatches_Status", "[Status] BETWEEN 1 AND 2");
                t.HasCheckConstraint("CK_BaggageMatches_Score", "[Score] BETWEEN 0 AND 100");
            });

        builder
            .Property(x => x.Note)
            .HasMaxLength(BaggageMatchEntity.Constraints.NoteMaxLength);

        // one decision per pair
        builder
            .HasIndex(x => new { x.ReportId, x.FoundBaggageId })
            .IsUnique()
            .HasFilter("[IsDeleted] = 0");

        // #10 rule: a found item can be confirmed for only ONE report. The handler checks it first (clear 409);
        // the filtered unique index is the last guard, e.g. when two employees confirm at the same moment.
        builder
            .HasIndex(x => x.FoundBaggageId)
            .IsUnique()
            .HasFilter("[Status] = 1 AND [IsDeleted] = 0")
            .HasDatabaseName("UX_BaggageMatches_FoundBaggageId_Confirmed");

        // and a report has only one confirmed found item
        builder
            .HasIndex(x => x.ReportId)
            .IsUnique()
            .HasFilter("[Status] = 1 AND [IsDeleted] = 0")
            .HasDatabaseName("UX_BaggageMatches_ReportId_Confirmed");

        builder
            .HasOne(x => x.Report)
            .WithMany()
            .HasForeignKey(x => x.ReportId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.FoundBaggage)
            .WithMany()
            .HasForeignKey(x => x.FoundBaggageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(x => x.DecidedBy)
            .WithMany()
            .HasForeignKey(x => x.DecidedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
