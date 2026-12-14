using Market.Domain.Common;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;

namespace Market.Domain.Entities.Baggage;

/// <summary>
/// A passenger's report of baggage that did not arrive, e.g. "my red suitcase from flight TK1021".
/// Later (#9) it is compared with found baggage, and its status follows the search (see LostBaggageStatus).
/// </summary>
public class LostBaggageReportEntity : BaseEntity
{
    /// <summary>
    /// The passenger who reported it (set from the logged-in user, never from the request).
    /// </summary>
    public int PassengerId { get; set; }

    public MarketUserEntity? Passenger { get; set; }

    /// <summary>
    /// The flight the baggage was checked in for.
    /// </summary>
    public int FlightId { get; set; }

    public FlightEntity? Flight { get; set; }

    /// <summary>
    /// Number from the passenger's tag stub, stored as in <see cref="BaggageTag.Normalize"/>. (optional)
    /// </summary>
    public string? TagNumber { get; set; }

    public BaggageType BaggageType { get; set; }

    /// <summary>
    /// Main colour, e.g. "crvena".
    /// </summary>
    public string Color { get; set; } = string.Empty;

    /// <summary>
    /// What the baggage looks like and what is inside, used to match it with found baggage.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Current status. The setter is private: the status changes only through <see cref="ChangeStatus"/>,
    /// so every change is also written to <see cref="StatusHistory"/> (#11).
    /// </summary>
    public LostBaggageStatus Status { get; private set; } = LostBaggageStatus.Reported;

    /// <summary>
    /// All status changes, oldest first (#11).
    /// </summary>
    public List<LostBaggageStatusHistoryEntity> StatusHistory { get; private set; } = [];

    /// <summary>
    /// When the passenger reported it (UTC), set by the server.
    /// </summary>
    public DateTime ReportedAtUtc { get; set; }

    /// <summary>
    /// Which status can follow which. Anything else is a mistake (e.g. Reported → Delivered skips the search and delivery).
    /// Normal path: Reported → Searching → Matched → OutForDelivery → Delivered.
    /// Matched → Searching: the passenger said the found item is not theirs (#12).
    /// DeclaredLost → Matched: the bag turned up after it was declared lost.
    /// Delivered and Compensated are final.
    /// </summary>
    private static readonly Dictionary<LostBaggageStatus, LostBaggageStatus[]> AllowedTransitions = new()
    {
        [LostBaggageStatus.Reported] = [LostBaggageStatus.Searching, LostBaggageStatus.Matched],
        [LostBaggageStatus.Searching] = [LostBaggageStatus.Matched, LostBaggageStatus.DeclaredLost],
        [LostBaggageStatus.Matched] = [LostBaggageStatus.OutForDelivery, LostBaggageStatus.Searching],
        [LostBaggageStatus.OutForDelivery] = [LostBaggageStatus.Delivered],
        [LostBaggageStatus.DeclaredLost] = [LostBaggageStatus.Compensated, LostBaggageStatus.Matched],
        [LostBaggageStatus.Delivered] = [],
        [LostBaggageStatus.Compensated] = []
    };

    /// <summary>
    /// Statuses that may follow the current one (e.g. for a dropdown on the staff side).
    /// </summary>
    public IReadOnlyList<LostBaggageStatus> NextStatuses => AllowedTransitions[Status];

    public bool CanChangeTo(LostBaggageStatus newStatus) => AllowedTransitions[Status].Contains(newStatus);

    /// <summary>
    /// First history row of a new report: (none) → Reported, by the passenger.
    /// </summary>
    public void MarkReported(int passengerId, DateTime nowUtc)
    {
        if (StatusHistory.Count > 0)
            throw new InvalidOperationException("Prijava već ima historiju statusa.");

        Status = LostBaggageStatus.Reported;
        ReportedAtUtc = nowUtc;
        StatusHistory.Add(new LostBaggageStatusHistoryEntity
        {
            OldStatus = null,
            NewStatus = LostBaggageStatus.Reported,
            ChangedAtUtc = nowUtc,
            ChangedById = passengerId
        });
    }

    /// <summary>
    /// The ONLY way to change the status: checks the transition and writes a history row.
    /// Handlers call <see cref="CanChangeTo"/> first and return 409 with a clear message;
    /// this exception is only a safety net for a programming mistake.
    /// </summary>
    /// <param name="changedById">Who changed it; null = the system (scheduler).</param>
    public void ChangeStatus(LostBaggageStatus newStatus, int? changedById, DateTime nowUtc, string? note = null)
    {
        if (!CanChangeTo(newStatus))
            throw new InvalidOperationException($"Status {Status} ne može preći u {newStatus}.");

        StatusHistory.Add(new LostBaggageStatusHistoryEntity
        {
            OldStatus = Status,
            NewStatus = newStatus,
            ChangedAtUtc = nowUtc,
            ChangedById = changedById,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });
        Status = newStatus;
    }

    /// <summary>
    /// The number shown to the passenger, e.g. id 42 → "LB000042". Not stored, it is made from the id.
    /// </summary>
    public static string FormatReferenceNumber(int id) => $"LB{id:D6}";

    /// <summary>
    /// The opposite of <see cref="FormatReferenceNumber"/>: " lb000042 " → 42.
    /// Returns null when the text is not a reference number (then it is searched as a tag or description).
    /// </summary>
    public static int? TryParseReferenceNumber(string? text)
    {
        var value = text?.Trim().ToUpperInvariant();

        if (value is null || value.Length < 3 || !value.StartsWith("LB"))
            return null;

        return int.TryParse(value.AsSpan(2), System.Globalization.NumberStyles.None, null, out var id) && id > 0
            ? id
            : null;
    }

    /// <summary>
    /// Single source of truth for technical/business constraints.
    /// Used in validators and EF configuration.
    /// </summary>
    public static class Constraints
    {
        public const int ColorMaxLength = 30;

        public const int DescriptionMaxLength = 1000;
    }
}
