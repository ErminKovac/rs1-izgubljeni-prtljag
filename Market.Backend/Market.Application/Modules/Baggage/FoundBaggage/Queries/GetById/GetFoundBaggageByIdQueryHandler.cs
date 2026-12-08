namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.GetById;

public sealed class GetFoundBaggageByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetFoundBaggageByIdQuery, GetFoundBaggageByIdQueryDto>
{
    public async Task<GetFoundBaggageByIdQueryDto> Handle(GetFoundBaggageByIdQuery request, CancellationToken ct)
    {
        var baggage = await ctx.FoundBaggage
            .Where(x => x.Id == request.Id)
            .Select(x => new GetFoundBaggageByIdQueryDto
            {
                Id = x.Id,
                AirportId = x.AirportId,
                AirportIataCode = x.Airport!.IataCode,
                AirportName = x.Airport!.Name,
                FlightId = x.FlightId,
                FlightNumber = x.Flight != null ? x.Flight.FlightNumber : null,
                TagNumber = x.TagNumber,
                BaggageType = x.BaggageType,
                Color = x.Color,
                Description = x.Description,
                FoundAtUtc = x.FoundAtUtc,
                RecordedById = x.RecordedById,
                RecordedByName = x.RecordedBy!.Firstname + " " + x.RecordedBy!.Lastname
            })
            .FirstOrDefaultAsync(ct);

        if (baggage is null)
            throw new MarketNotFoundException($"Pronađeni prtljag (ID={request.Id}) nije pronađen.");

        return baggage;
    }
}
