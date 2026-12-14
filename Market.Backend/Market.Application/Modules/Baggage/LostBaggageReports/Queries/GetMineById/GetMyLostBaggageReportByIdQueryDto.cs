namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;

public sealed class GetMyLostBaggageReportByIdQueryDto
{
    public required int Id { get; init; }
    public required string ReferenceNumber { get; init; }

    public required int FlightId { get; init; }
    public required string FlightNumber { get; init; }
    public required string AirlineName { get; init; }
    public required string DepartureAirportIataCode { get; init; }
    public required string DepartureAirportName { get; init; }
    public required string ArrivalAirportIataCode { get; init; }
    public required string ArrivalAirportName { get; init; }
    public required DateTime FlightDepartureTimeUtc { get; init; }
    public required DateTime FlightArrivalTimeUtc { get; init; }

    public string? TagNumber { get; init; }
    public required BaggageType BaggageType { get; init; }
    public required string Color { get; init; }
    public required string Description { get; init; }

    public required LostBaggageStatus Status { get; init; }
    public required DateTime ReportedAtUtc { get; init; }

    /// <summary>All status changes, oldest first (#11).</summary>
    public required List<LostBaggageStatusHistoryItemDto> StatusHistory { get; init; }
}

public sealed class LostBaggageStatusHistoryItemDto
{
    public LostBaggageStatus? OldStatus { get; init; }
    public required LostBaggageStatus NewStatus { get; init; }
    public required DateTime ChangedAtUtc { get; init; }

    /// <summary>
    /// Who changed it, as the passenger sees it: Passenger (themselves), Staff (employee, courier, admin) or System.
    /// Staff names are not shown to passengers.
    /// </summary>
    public required StatusChangedBy ChangedBy { get; init; }

    public string? Note { get; init; }
}

public enum StatusChangedBy
{
    Passenger = 1,
    Staff = 2,
    System = 3
}
