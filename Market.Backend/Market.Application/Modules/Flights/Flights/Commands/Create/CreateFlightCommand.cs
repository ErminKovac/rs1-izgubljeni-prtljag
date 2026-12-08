namespace Market.Application.Modules.Flights.Flights.Commands.Create;

public sealed class CreateFlightCommand : IRequest<int>
{
    /// <summary>Flight number, e.g. "TK1022" or "tk 1022" (spaces are removed, letters upper-cased).</summary>
    public required string FlightNumber { get; set; }

    /// <summary>Airline that operates the flight; the flight number must start with its IATA code.</summary>
    public required int AirlineId { get; set; }

    public required int DepartureAirportId { get; set; }

    /// <summary>Must be different from <see cref="DepartureAirportId"/>.</summary>
    public required int ArrivalAirportId { get; set; }

    /// <summary>Scheduled departure (UTC, e.g. "2026-12-15T09:40:00Z").</summary>
    public required DateTime DepartureTimeUtc { get; set; }

    /// <summary>Scheduled arrival (UTC); must be after the departure.</summary>
    public required DateTime ArrivalTimeUtc { get; set; }
}
