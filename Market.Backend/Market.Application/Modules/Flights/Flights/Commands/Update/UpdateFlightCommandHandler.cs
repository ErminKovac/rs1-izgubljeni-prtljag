using Market.Application.Modules.Flights.Flights.Common;

namespace Market.Application.Modules.Flights.Flights.Commands.Update;

public sealed class UpdateFlightCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateFlightCommand, Unit>
{
    public async Task<Unit> Handle(UpdateFlightCommand request, CancellationToken ct)
    {
        var flight = await ctx.Flights
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (flight is null)
            throw new MarketNotFoundException($"Let (ID={request.Id}) nije pronađen.");

        var flightNumber = FlightEntity.NormalizeFlightNumber(request.FlightNumber);

        await FlightRules.EnsureValidAsync(ctx, flight.Id, flightNumber, request.AirlineId,
            request.DepartureAirportId, request.ArrivalAirportId, request.DepartureTimeUtc, ct);

        flight.FlightNumber = flightNumber;
        flight.AirlineId = request.AirlineId;
        flight.DepartureAirportId = request.DepartureAirportId;
        flight.ArrivalAirportId = request.ArrivalAirportId;
        flight.DepartureTimeUtc = request.DepartureTimeUtc;
        flight.ArrivalTimeUtc = request.ArrivalTimeUtc;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
