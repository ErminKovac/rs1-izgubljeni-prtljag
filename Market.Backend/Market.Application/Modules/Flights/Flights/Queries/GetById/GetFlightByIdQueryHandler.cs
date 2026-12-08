namespace Market.Application.Modules.Flights.Flights.Queries.GetById;

public sealed class GetFlightByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetFlightByIdQuery, GetFlightByIdQueryDto>
{
    public async Task<GetFlightByIdQueryDto> Handle(GetFlightByIdQuery request, CancellationToken ct)
    {
        var flight = await ctx.Flights
            .Where(x => x.Id == request.Id)
            .Select(x => new GetFlightByIdQueryDto
            {
                Id = x.Id,
                FlightNumber = x.FlightNumber,
                AirlineId = x.AirlineId,
                AirlineIataCode = x.Airline!.IataCode,
                AirlineName = x.Airline!.Name,
                DepartureAirportId = x.DepartureAirportId,
                DepartureAirportIataCode = x.DepartureAirport!.IataCode,
                DepartureAirportName = x.DepartureAirport!.Name,
                DepartureCityName = x.DepartureAirport!.City!.Name,
                ArrivalAirportId = x.ArrivalAirportId,
                ArrivalAirportIataCode = x.ArrivalAirport!.IataCode,
                ArrivalAirportName = x.ArrivalAirport!.Name,
                ArrivalCityName = x.ArrivalAirport!.City!.Name,
                DepartureTimeUtc = x.DepartureTimeUtc,
                ArrivalTimeUtc = x.ArrivalTimeUtc
            })
            .FirstOrDefaultAsync(ct);

        if (flight is null)
            throw new MarketNotFoundException($"Let (ID={request.Id}) nije pronađen.");

        return flight;
    }
}
