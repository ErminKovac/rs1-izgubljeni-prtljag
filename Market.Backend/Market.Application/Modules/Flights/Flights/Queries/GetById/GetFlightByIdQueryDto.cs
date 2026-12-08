namespace Market.Application.Modules.Flights.Flights.Queries.GetById;

public sealed class GetFlightByIdQueryDto
{
    public required int Id { get; init; }
    public required string FlightNumber { get; init; }

    public required int AirlineId { get; init; }
    public required string AirlineIataCode { get; init; }
    public required string AirlineName { get; init; }

    public required int DepartureAirportId { get; init; }
    public required string DepartureAirportIataCode { get; init; }
    public required string DepartureAirportName { get; init; }
    public required string DepartureCityName { get; init; }

    public required int ArrivalAirportId { get; init; }
    public required string ArrivalAirportIataCode { get; init; }
    public required string ArrivalAirportName { get; init; }
    public required string ArrivalCityName { get; init; }

    public required DateTime DepartureTimeUtc { get; init; }
    public required DateTime ArrivalTimeUtc { get; init; }
}
