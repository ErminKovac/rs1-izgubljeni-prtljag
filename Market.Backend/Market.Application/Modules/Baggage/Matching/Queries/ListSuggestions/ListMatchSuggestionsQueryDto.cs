namespace Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;

public sealed class ListMatchSuggestionsQueryDto
{
    /// <summary>0-100, see BaggageMatchScorer.</summary>
    public required int Score { get; init; }
    public required IReadOnlyList<MatchReason> Reasons { get; init; }

    public required MatchSuggestionReportDto Report { get; init; }
    public required MatchSuggestionFoundDto Found { get; init; }
}

public sealed class MatchSuggestionReportDto
{
    public required int Id { get; init; }
    public required string ReferenceNumber { get; init; }
    public required string PassengerName { get; init; }
    public required string FlightNumber { get; init; }
    public required string ArrivalAirportIataCode { get; init; }
    public required DateTime FlightDepartureTimeUtc { get; init; }
    public string? TagNumber { get; init; }
    public required BaggageType BaggageType { get; init; }
    public required string Color { get; init; }
    public required string Description { get; init; }
    public required LostBaggageStatus Status { get; init; }
    public required DateTime ReportedAtUtc { get; init; }
}

public sealed class MatchSuggestionFoundDto
{
    public required int Id { get; init; }
    public required string AirportIataCode { get; init; }
    public string? FlightNumber { get; init; }
    public string? TagNumber { get; init; }
    public required BaggageType BaggageType { get; init; }
    public required string Color { get; init; }
    public required string Description { get; init; }
    public required DateTime FoundAtUtc { get; init; }
}
