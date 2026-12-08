namespace Market.Application.Modules.Flights.Airlines.Commands.Delete;

public sealed class DeleteAirlineCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteAirlineCommand, Unit>
{
    public async Task<Unit> Handle(DeleteAirlineCommand request, CancellationToken ct)
    {
        var airline = await ctx.Airlines.FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (airline is null)
            throw new MarketNotFoundException($"Aviokompanija (ID={request.Id}) nije pronađena.");

        // Soft delete is an UPDATE, so the FK from Flights (Restrict) does not stop it: the rule is checked here.
        // Later the compensation claims (#15) will also need the airline (maximum amount, search period).
        if (await ctx.Flights.AnyAsync(f => f.AirlineId == airline.Id, ct))
            throw new MarketConflictException(
                $"Aviokompanija {airline.Name} se ne može obrisati jer ima letove. Prvo obrišite te letove.");

        ctx.Airlines.Remove(airline);
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
