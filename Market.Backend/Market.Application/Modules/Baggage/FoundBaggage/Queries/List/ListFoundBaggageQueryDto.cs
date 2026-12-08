namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.List;

public sealed class ListFoundBaggageQueryDto
{
    public required int Id { get; init; }

    public required int AirportId { get; init; }
    public required string AirportIataCode { get; init; }
    public required string AirportName { get; init; }

    public int? FlightId { get; init; }
    public string? FlightNumber { get; init; }

    public string? TagNumber { get; init; }
    public required BaggageType BaggageType { get; init; }
    public required string Color { get; init; }
    public required string Description { get; init; }
    public required DateTime FoundAtUtc { get; init; }

    public required int RecordedById { get; init; }
    public required string RecordedByName { get; init; }
}
