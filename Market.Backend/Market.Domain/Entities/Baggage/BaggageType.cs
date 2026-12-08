namespace Market.Domain.Entities.Baggage;

/// <summary>
/// Kind of a piece of baggage. Used by found baggage (#8) and later by lost baggage reports (#6),
/// so the two can be compared when a match is proposed (#9).
/// Stored as int; the numbers must not change once data exists.
/// </summary>
public enum BaggageType
{
    Suitcase = 1,
    Backpack = 2,
    Bag = 3,
    SportsEquipment = 4,
    Stroller = 5,
    Other = 99
}
