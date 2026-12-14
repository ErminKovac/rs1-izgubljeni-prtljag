namespace Market.Application.Modules.Baggage.Matching;

/// <summary>
/// Why a found item may be the reported baggage (#9). Shown to the employee next to the score.
/// Sent as a number, like the other enums.
/// </summary>
public enum MatchReason
{
    /// <summary>The same tag number (strongest sign: the tag is unique per bag).</summary>
    SameTag = 1,

    /// <summary>Found with the same flight.</summary>
    SameFlight = 2,

    /// <summary>Found at the airport where the flight landed (the found item has no flight).</summary>
    SameAirport = 3,

    SameType = 4,

    /// <summary>One colour contains the other ("plava" / "tamnoplava").</summary>
    SimilarColor = 5,

    /// <summary>The descriptions share words (kofer, točkići, naljepnica …).</summary>
    SimilarDescription = 6
}
