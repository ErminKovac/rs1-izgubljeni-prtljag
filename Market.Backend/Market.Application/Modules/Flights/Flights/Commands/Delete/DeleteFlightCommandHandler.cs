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

        // Nothing references flights yet. When lost baggage reports (#7) and found baggage are added,
        // this handler gets the same check as DeleteAirportCommandHandler (flight in use → 409).
        ctx.Flights.Remove(flight); // soft delete (see DatabaseContext.ApplyAuditAndSoftDelete)
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
