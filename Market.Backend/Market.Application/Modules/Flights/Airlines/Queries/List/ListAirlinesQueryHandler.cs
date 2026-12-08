namespace Market.Application.Modules.Flights.Airlines.Queries.List;

public sealed class ListAirlinesQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListAirlinesQuery, PageResult<ListAirlinesQueryDto>>
{
    public async Task<PageResult<ListAirlinesQueryDto>> Handle(ListAirlinesQuery request, CancellationToken ct)
    {
        var q = ctx.Airlines.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            q = q.Where(x => x.Name.ToLower().Contains(term) || x.IataCode.ToLower().Contains(term));
        }

        if (request.HasFlights is bool hasFlights)
            q = q.Where(x => x.Flights.Any() == hasFlights);

        var projectedQuery = q.OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Select(x => new ListAirlinesQueryDto
            {
                Id = x.Id,
                IataCode = x.IataCode,
                Name = x.Name,
                MaxCompensationAmount = x.MaxCompensationAmount,
                SearchPeriodDays = x.SearchPeriodDays,
                FlightsCount = x.Flights.Count()
            });

        return await PageResult<ListAirlinesQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
