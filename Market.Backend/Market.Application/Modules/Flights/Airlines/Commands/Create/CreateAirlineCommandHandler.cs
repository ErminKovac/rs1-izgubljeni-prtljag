namespace Market.Application.Modules.Flights.Airlines.Commands.Create;

public sealed class CreateAirlineCommandHandler(IAppDbContext ctx)
    : IRequestHandler<CreateAirlineCommand, int>
{
    public async Task<int> Handle(CreateAirlineCommand request, CancellationToken ct)
    {
        var iataCode = AirlineEntity.NormalizeIataCode(request.IataCode);

        // The IATA designator identifies the airline → 409 if another (non-deleted) airline already has it.
        if (await ctx.Airlines.AnyAsync(x => x.IataCode == iataCode, ct))
            throw new MarketConflictException($"Aviokompanija s IATA oznakom {iataCode} već postoji.");

        var airline = new AirlineEntity
        {
            IataCode = iataCode,
            Name = request.Name.Trim(),
            MaxCompensationAmount = request.MaxCompensationAmount,
            SearchPeriodDays = request.SearchPeriodDays
        };

        ctx.Airlines.Add(airline);
        await ctx.SaveChangesAsync(ct);

        return airline.Id;
    }
}
