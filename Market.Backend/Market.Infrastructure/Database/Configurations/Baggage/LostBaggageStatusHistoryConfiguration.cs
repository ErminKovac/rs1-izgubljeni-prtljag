using Market.Domain.Entities.Baggage;

namespace Market.Infrastructure.Database.Configurations.Baggage;

public sealed class LostBaggageStatusHistoryConfiguration : IEntityTypeConfiguration<LostBaggageStatusHistoryEntity>
{
    public void Configure(EntityTypeBuilder<LostBaggageStatusHistoryEntity> builder)
    {
        builder
            .ToTable("LostBaggageStatusHistory", t =>
            {
                t.HasCheckConstraint("CK_LostBaggageStatusHistory_NewStatus", "[NewStatus] BETWEEN 1 AND 7");
                t.HasCheckConstraint("CK_LostBaggageStatusHistory_OldStatus", "[OldStatus] IS NULL OR [OldStatus] BETWEEN 1 AND 7");
            });

        builder
            .Property(x => x.Note)
            .HasMaxLength(LostBaggageStatusHistoryEntity.Constraints.NoteMaxLength);

        // the details page reads one report's history in time order
        builder
            .HasIndex(x => new { x.ReportId, x.ChangedAtUtc });

        // the history belongs to the report (reports are never hard-deleted, so Cascade never actually removes history)
        builder
            .HasOne(x => x.Report)
            .WithMany(x => x.StatusHistory)
            .HasForeignKey(x => x.ReportId)
            .OnDelete(DeleteBehavior.Cascade);

        // a user who changed a status cannot be hard-deleted (the history must keep who did it)
        builder
            .HasOne(x => x.ChangedBy)
            .WithMany()
            .HasForeignKey(x => x.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
