using Market.Domain.Common;
using Market.Domain.Entities.Identity;

namespace Market.Domain.Entities.Baggage;

/// <summary>
/// An employee's decision about the pair "lost report ↔ found item" (#10).
/// Rules (also guarded by unique indexes in the database, see BaggageMatchConfiguration):
///   - one decision per pair (a rejected pair is not suggested again);
///   - a found item has at most ONE confirmed match;
///   - a report has at most ONE confirmed match.
/// </summary>
public class BaggageMatchEntity : BaseEntity
{
    public int ReportId { get; set; }
    public LostBaggageReportEntity? Report { get; set; }

    public int FoundBaggageId { get; set; }
    public FoundBaggageEntity? FoundBaggage { get; set; }

    public BaggageMatchStatus Status { get; set; }

    /// <summary>The score (0-100) the pair had when the employee decided, for later checks.</summary>
    public int Score { get; set; }

    public int DecidedById { get; set; }
    public MarketUserEntity? DecidedBy { get; set; }

    public DateTime DecidedAtUtc { get; set; }

    /// <summary>Optional reason, e.g. "Putnik potvrdio privjesak". (optional)</summary>
    public string? Note { get; set; }

    public static class Constraints
    {
        public const int NoteMaxLength = 500;
    }
}
