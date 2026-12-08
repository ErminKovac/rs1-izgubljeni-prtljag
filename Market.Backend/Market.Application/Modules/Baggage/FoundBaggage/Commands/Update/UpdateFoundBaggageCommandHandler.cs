using Market.Application.Modules.Baggage.FoundBaggage.Common;

namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Update;

public sealed class UpdateFoundBaggageCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateFoundBaggageCommand, Unit>
{
    public async Task<Unit> Handle(UpdateFoundBaggageCommand request, CancellationToken ct)
    {
        var baggage = await ctx.FoundBaggage
            .FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (baggage is null)
            throw new MarketNotFoundException($"Pronađeni prtljag (ID={request.Id}) nije pronađen.");

        await FoundBaggageRules.EnsureValidAsync(ctx, request.AirportId, request.FlightId, ct);

        baggage.AirportId = request.AirportId;
        baggage.FlightId = request.FlightId;
        baggage.TagNumber = FoundBaggageEntity.NormalizeTagNumber(request.TagNumber);
        baggage.BaggageType = request.BaggageType;
        baggage.Color = request.Color.Trim();
        baggage.Description = request.Description.Trim();
        baggage.FoundAtUtc = request.FoundAtUtc;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
