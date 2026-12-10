namespace Market.Application.Modules.Flights.Flights.Commands.Delete;

public sealed class DeleteFlightCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteFlightCommand, Unit>
{
    public async Task<Unit> Handle(DeleteFlightCommand request, CancellationToken ct)
    {
        var flight = await ctx.Flights
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (flight is null)
            throw new MarketNotFoundException($"Let (ID={request.Id}) nije pronađen.");

        // Soft delete is an UPDATE, so the FK (Restrict) does not run: the rule is checked here.
        // Found baggage (#8) and lost baggage reports (#6) may point to the flight.
        if (await ctx.FoundBaggage.AnyAsync(b => b.FlightId == flight.Id, ct))
            throw new MarketConflictException(
                $"Let {flight.FlightNumber} se ne može obrisati jer je uz njega evidentiran pronađeni prtljag.");

        if (await ctx.LostBaggageReports.AnyAsync(r => r.FlightId == flight.Id, ct))
            throw new MarketConflictException(
                $"Let {flight.FlightNumber} se ne može obrisati jer postoje prijave izgubljenog prtljaga za njega.");

        ctx.Flights.Remove(flight); // soft delete (see DatabaseContext.ApplyAuditAndSoftDelete)
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
