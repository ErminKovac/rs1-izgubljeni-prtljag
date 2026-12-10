namespace Market.Domain.Entities.Baggage;

/// <summary>
/// Where a lost baggage report is in its life.
/// Normal path: Reported → Searching → Matched → OutForDelivery → Delivered.
/// If the airline's search period runs out: Searching → DeclaredLost → Compensated.
/// Stored as int; the numbers must not change once data exists.
/// </summary>
public enum LostBaggageStatus
{
    /// <summary>The passenger has just reported it (#6).</summary>
    Reported = 1,

    /// <summary>Staff are looking for it.</summary>
    Searching = 2,

    /// <summary>A found item was confirmed as this baggage (#10).</summary>
    Matched = 3,

    /// <summary>A courier is bringing it to the passenger (#13).</summary>
    OutForDelivery = 4,

    /// <summary>The passenger got the baggage back (closed).</summary>
    Delivered = 5,

    /// <summary>The search period ran out without a match (#14).</summary>
    DeclaredLost = 6,

    /// <summary>The passenger was paid compensation (#17) (closed).</summary>
    Compensated = 7
}
