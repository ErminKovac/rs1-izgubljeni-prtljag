namespace Market.Application.Modules.Flights.Airlines.Queries.GetById;

public sealed class GetAirlineByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetAirlineByIdQuery, GetAirlineByIdQueryDto>
{
    public async Task<GetAirlineByIdQueryDto> Handle(GetAirlineByIdQuery request, CancellationToken ct)
    {
        var airline = await ctx.Airlines
            .Where(x => x.Id == request.Id)
            .Select(x => new GetAirlineByIdQueryDto
            {
                Id = x.Id,
                IataCode = x.IataCode,
                Name = x.Name,
                MaxCompensationAmount = x.MaxCompensationAmount,
                SearchPeriodDays = x.SearchPeriodDays,
                FlightsCount = x.Flights.Count() // the global IsDeleted filter also applies here
            })
            .FirstOrDefaultAsync(ct);

        if (airline is null)
            throw new MarketNotFoundException($"Aviokompanija (ID={request.Id}) nije pronađena.");

        return airline;
    }
}
