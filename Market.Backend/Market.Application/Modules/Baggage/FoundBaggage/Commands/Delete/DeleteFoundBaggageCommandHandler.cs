namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Delete;

public sealed class DeleteFoundBaggageCommandHandler(IAppDbContext ctx)
    : IRequestHandler<DeleteFoundBaggageCommand, Unit>
{
    public async Task<Unit> Handle(DeleteFoundBaggageCommand request, CancellationToken ct)
    {
        var baggage = await ctx.FoundBaggage
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (baggage is null)
            throw new MarketNotFoundException($"Pronađeni prtljag (ID={request.Id}) nije pronađen.");

        // RULE OF ISSUE #8: found baggage with a CONFIRMED match cannot be deleted (409).
        // Matches (BaggageMatchEntity) come with issues #9 (proposal) and #10 (confirm / reject).
        // Until then no match can exist, so the rule cannot be broken. When #9/#10 add the table,
        // replace the line below with a real query, e.g.:
        //
        //   var hasConfirmedMatch = await ctx.BaggageMatches.AnyAsync(
        //       m => m.FoundBaggageId == baggage.Id && m.Status == BaggageMatchStatus.Confirmed, ct);
        //
        // (unit test DeleteFoundBaggage_WithConfirmedMatch_... is then added in FoundBaggageUnitTests).
        var hasConfirmedMatch = false;

        if (hasConfirmedMatch)
            throw new MarketConflictException(
                "Pronađeni prtljag se ne može obrisati jer je potvrđeno poklapanje s prijavom putnika.");

        ctx.FoundBaggage.Remove(baggage); // soft delete
        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
