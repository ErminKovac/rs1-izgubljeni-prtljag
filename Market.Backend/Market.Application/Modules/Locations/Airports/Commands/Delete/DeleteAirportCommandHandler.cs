namespace Market.Application.Modules.Locations.Airports.Commands.Delete;

public sealed class DeleteAirportCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteAirportCommand, Unit>
{
    public async Task<Unit> Handle(DeleteAirportCommand request, CancellationToken ct)
    {
        var airport = await ctx.Airports
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (airport is null)
            throw new MarketNotFoundException($"Aerodrom (ID={request.Id}) nije pronađen.");

        // Same rule as for cities: soft delete is an UPDATE, so the FK (Restrict) does not run.
        // Flights (#4) use the airport as departure or arrival.
        var hasFlights = await ctx.Flights
            .AnyAsync(f => f.DepartureAirportId == airport.Id || f.ArrivalAirportId == airport.Id, ct);

        if (hasFlights)
            throw new MarketConflictException(
                $"Aerodrom {airport.IataCode} se ne može obrisati jer ga koriste letovi. Prvo obrišite te letove.");

        // Found baggage (#8) is recorded at an airport.
        if (await ctx.FoundBaggage.AnyAsync(b => b.AirportId == airport.Id, ct))
            throw new MarketConflictException(
                $"Aerodrom {airport.IataCode} se ne može obrisati jer na njemu postoji evidentiran pronađeni prtljag.");

        // Airport employees (#5) work at an airport.
        if (await ctx.Users.AnyAsync(u => u.AirportId == airport.Id, ct))
            throw new MarketConflictException(
                $"Aerodrom {airport.IataCode} se ne može obrisati jer na njemu rade službenici. Prvo im promijenite aerodrom.");

        ctx.Airports.Remove(airport);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
