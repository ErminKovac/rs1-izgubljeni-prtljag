namespace Market.Application.Modules.Flights.Flights.Commands.Update;

public sealed class UpdateFlightCommand : IRequest<Unit>
{
    /// <summary>Taken from the route (PUT /Flights/{id}), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public required string FlightNumber { get; set; }

    public required int AirlineId { get; set; }

    public required int DepartureAirportId { get; set; }

    public required int ArrivalAirportId { get; set; }

    public required DateTime DepartureTimeUtc { get; set; }

    public required DateTime ArrivalTimeUtc { get; set; }
}
