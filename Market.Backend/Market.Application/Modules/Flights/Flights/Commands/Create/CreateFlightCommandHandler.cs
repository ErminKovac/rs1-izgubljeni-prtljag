using Market.Application.Modules.Flights.Flights.Common;

namespace Market.Application.Modules.Flights.Flights.Commands.Create;

public sealed class CreateFlightCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateFlightCommand, int>
{
    public async Task<int> Handle(CreateFlightCommand request, CancellationToken ct)
    {
        var flightNumber = FlightEntity.NormalizeFlightNumber(request.FlightNumber);

        // Rules that need the database (404 / 409) are in one shared place, used by create and update.
        await FlightRules.EnsureValidAsync(ctx, flightId: null, flightNumber, request.AirlineId,
            request.DepartureAirportId, request.ArrivalAirportId, request.DepartureTimeUtc, ct);

        var flight = new FlightEntity
        {
            FlightNumber = flightNumber,
            AirlineId = request.AirlineId,
            DepartureAirportId = request.DepartureAirportId,
            ArrivalAirportId = request.ArrivalAirportId,
            DepartureTimeUtc = request.DepartureTimeUtc,
            ArrivalTimeUtc = request.ArrivalTimeUtc
        };

        ctx.Flights.Add(flight);
        await ctx.SaveChangesAsync(ct);

        return flight.Id;
    }
}
