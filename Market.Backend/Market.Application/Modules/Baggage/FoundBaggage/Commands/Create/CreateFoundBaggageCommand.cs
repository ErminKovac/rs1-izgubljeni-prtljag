namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Create;

/// <summary>
/// Records found baggage. The employee who records it is the logged-in user (not part of the request).
/// </summary>
public sealed class CreateFoundBaggageCommand : IRequest<int>
{
    /// <summary>Airport where the baggage was found.</summary>
    public required int AirportId { get; set; }

    /// <summary>Flight the baggage came with, if known; it must depart from or arrive at the airport. (optional)</summary>
    public int? FlightId { get; set; }

    /// <summary>Number from the baggage tag, e.g. "TK123456" (spaces removed, upper-cased). (optional)</summary>
    public string? TagNumber { get; set; }

    public required BaggageType BaggageType { get; set; }

    public required string Color { get; set; }

    public required string Description { get; set; }

    /// <summary>When the baggage was found (UTC); not in the future.</summary>
    public required DateTime FoundAtUtc { get; set; }
}
