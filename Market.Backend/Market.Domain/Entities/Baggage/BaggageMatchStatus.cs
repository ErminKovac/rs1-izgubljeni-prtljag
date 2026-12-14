namespace Market.Domain.Entities.Baggage;

/// <summary>
/// The employee's decision about a suggested pair (#10). Stored as int; the numbers must not change.
/// </summary>
public enum BaggageMatchStatus
{
    /// <summary>The found item IS the reported baggage; the report moves to "Matched".</summary>
    Confirmed = 1,

    /// <summary>Not the same bag; the pair is not suggested again.</summary>
    Rejected = 2
}
