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

    public LostBaggageStatus Status { get; set; } = LostBaggageStatus.Reported;

    /// <summary>
    /// When the passenger reported it (UTC), set by the server.
    /// </summary>
    public DateTime ReportedAtUtc { get; set; }

    /// <summary>
    /// The number shown to the passenger, e.g. id 42 → "LB000042". Not stored, it is made from the id.
    /// </summary>
    public static string FormatReferenceNumber(int id) => $"LB{id:D6}";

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
