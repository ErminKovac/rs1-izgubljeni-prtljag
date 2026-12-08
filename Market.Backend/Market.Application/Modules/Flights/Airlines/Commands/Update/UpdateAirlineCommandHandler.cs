namespace Market.Application.Modules.Flights.Airlines.Commands.Update;

public sealed class UpdateAirlineCommandHandler(IAppDbContext ctx)
    : IRequestHandler<UpdateAirlineCommand, Unit>
{
    public async Task<Unit> Handle(UpdateAirlineCommand request, CancellationToken ct)
    {
        var airline = await ctx.Airlines.FirstOrDefaultAsync(x => x.Id == request.Id, ct);

        if (airline is null)
            throw new MarketNotFoundException($"Aviokompanija (ID={request.Id}) nije pronađena.");

        var iataCode = AirlineEntity.NormalizeIataCode(request.IataCode);

        if (iataCode != airline.IataCode)
        {
            if (await ctx.Airlines.AnyAsync(x => x.Id != request.Id && x.IataCode == iataCode, ct))
                throw new MarketConflictException($"Aviokompanija s IATA oznakom {iataCode} već postoji.");

            // Every flight number starts with the airline code (TK1022). A new code would make all existing
            // flights of this airline wrong, so the code can be changed only while the airline has no flights.
            if (await ctx.Flights.AnyAsync(f => f.AirlineId == airline.Id, ct))
                throw new MarketBusinessRuleException("airline.iataCodeInUse",
                    $"IATA oznaka se ne može promijeniti jer aviokompanija ima letove s brojevima {airline.IataCode}…");
        }

        airline.IataCode = iataCode;
        airline.Name = request.Name.Trim();
        airline.MaxCompensationAmount = request.MaxCompensationAmount;
        airline.SearchPeriodDays = request.SearchPeriodDays;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
