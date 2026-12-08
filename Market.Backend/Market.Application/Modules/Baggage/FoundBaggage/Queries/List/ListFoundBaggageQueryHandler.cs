namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.List;

public sealed class ListFoundBaggageQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListFoundBaggageQuery, PageResult<ListFoundBaggageQueryDto>>
{
    public async Task<PageResult<ListFoundBaggageQueryDto>> Handle(ListFoundBaggageQuery request, CancellationToken ct)
    {
        // Each filter adds a Where to the IQueryable; EF builds one SQL query (WHERE + COUNT + OFFSET/FETCH).
        var q = ctx.FoundBaggage.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            // tags are stored without spaces, so the term is compared the same way
            var tagTerm = FoundBaggageEntity.NormalizeTagNumber(request.Search);
            q = q.Where(x => (x.TagNumber != null && tagTerm != null && x.TagNumber.Contains(tagTerm))
                             || x.Description.ToLower().Contains(term));
        }

        if (request.AirportId is not null)
        {
            q = q.Where(x => x.AirportId == request.AirportId);
        }

        if (request.BaggageType is not null)
        {
            q = q.Where(x => x.BaggageType == request.BaggageType);
        }

        if (!string.IsNullOrWhiteSpace(request.Color))
        {
            var color = request.Color.Trim().ToLower();
            q = q.Where(x => x.Color.ToLower().Contains(color));
        }

        if (request.FoundFromUtc is not null)
        {
            q = q.Where(x => x.FoundAtUtc >= request.FoundFromUtc);
        }

        if (request.FoundToUtc is not null)
        {
            q = q.Where(x => x.FoundAtUtc < request.FoundToUtc);
        }

        // Newest first (the employee usually looks at what was found recently); Id keeps paging stable.
        var projectedQuery = q.OrderByDescending(x => x.FoundAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new ListFoundBaggageQueryDto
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
            });

        return await PageResult<ListFoundBaggageQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
