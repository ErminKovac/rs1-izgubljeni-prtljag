using Market.Domain.Common;
using Market.Domain.Entities.Identity;

namespace Market.Domain.Entities.Baggage;

/// <summary>
/// One row per status change of a lost baggage report (#11): from which status to which, when and by whom.
/// Rows are only added, never changed, so the history can be trusted.
/// Created only through <see cref="LostBaggageReportEntity.MarkReported"/> and <see cref="LostBaggageReportEntity.ChangeStatus"/>.
/// </summary>
public class LostBaggageStatusHistoryEntity : BaseEntity
{
    public int ReportId { get; set; }

    public LostBaggageReportEntity? Report { get; set; }

    /// <summary>
    /// Status before the change; null for the first row (the report was just created).
    /// </summary>
    public LostBaggageStatus? OldStatus { get; set; }

    public LostBaggageStatus NewStatus { get; set; }

    /// <summary>
    /// When the status changed (UTC).
    /// </summary>
    public DateTime ChangedAtUtc { get; set; }

    /// <summary>
    /// Who changed it: the passenger, an employee or a courier. Null = the system (e.g. the scheduler in #14).
    /// </summary>
    public int? ChangedById { get; set; }

    public MarketUserEntity? ChangedBy { get; set; }

    /// <summary>
    /// Optional short reason, e.g. "Pronađen na traci 3". (optional)
    /// </summary>
    public string? Note { get; set; }

    public static class Constraints
    {
        public const int NoteMaxLength = 500;
    }
}
