namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.ListMine;

public sealed class ListMyLostBaggageReportsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<ListMyLostBaggageReportsQuery, PageResult<ListMyLostBaggageReportsQueryDto>>
{
    public async Task<PageResult<ListMyLostBaggageReportsQueryDto>> Handle(ListMyLostBaggageReportsQuery request, CancellationToken ct)
    {
        var passengerId = currentUser.UserId
            ?? throw new MarketUnauthorizedException("Korisnik nije prijavljen.");

        // The first and most important filter: only the logged-in passenger's own reports.
        var q = ctx.LostBaggageReports.AsNoTracking()
            .Where(x => x.PassengerId == passengerId);

        if (request.Status is not null)
        {
            q = q.Where(x => x.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            var tagTerm = BaggageTag.Normalize(request.Search);
            var referenceId = LostBaggageReportEntity.TryParseReferenceNumber(request.Search);

            q = q.Where(x => (referenceId != null && x.Id == referenceId)
                             || (tagTerm != null && x.TagNumber != null && x.TagNumber.Contains(tagTerm))
                             || x.Description.ToLower().Contains(term));
        }

        // Newest first; Id keeps paging stable when two reports have the same time.
        var projectedQuery = q.OrderByDescending(x => x.ReportedAtUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new ListMyLostBaggageReportsQueryDto
            {
                Id = x.Id,
                ReferenceNumber = LostBaggageReportEntity.FormatReferenceNumber(x.Id),
                FlightId = x.FlightId,
                FlightNumber = x.Flight!.FlightNumber,
                DepartureAirportIataCode = x.Flight!.DepartureAirport!.IataCode,
                ArrivalAirportIataCode = x.Flight!.ArrivalAirport!.IataCode,
                FlightDepartureTimeUtc = x.Flight!.DepartureTimeUtc,
                TagNumber = x.TagNumber,
                BaggageType = x.BaggageType,
                Color = x.Color,
                Status = x.Status,
                ReportedAtUtc = x.ReportedAtUtc
            });

        return await PageResult<ListMyLostBaggageReportsQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
