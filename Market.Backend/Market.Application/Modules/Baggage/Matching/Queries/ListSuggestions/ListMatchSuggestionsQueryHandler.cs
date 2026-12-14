namespace Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;

/// <summary>
/// Two steps:
/// 1) SQL finds CANDIDATE pairs cheaply: an open report and a found item that was found after the flight took off
///    and shares at least the tag, the flight or the airport. Pairs that share nothing never leave the database,
///    and neither do pairs already decided or found items already confirmed (#10).
/// 2) C# scores each candidate (BaggageMatchScorer), drops low scores, sorts by score and pages the list.
/// The score cannot be sorted in SQL (word comparison of descriptions), which is why paging is done in memory.
/// </summary>
public sealed class ListMatchSuggestionsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListMatchSuggestionsQuery, PageResult<ListMatchSuggestionsQueryDto>>
{
    /// <summary>Only reports that are still looked for get suggestions.</summary>
    private static readonly LostBaggageStatus[] OpenStatuses = [LostBaggageStatus.Reported, LostBaggageStatus.Searching];

    public async Task<PageResult<ListMatchSuggestionsQueryDto>> Handle(ListMatchSuggestionsQuery request, CancellationToken ct)
    {
        var reports = ctx.LostBaggageReports.AsNoTracking()
            .Where(r => OpenStatuses.Contains(r.Status));
        if (request.ReportId is not null)
            reports = reports.Where(r => r.Id == request.ReportId);

        // a found item already confirmed for some report is not offered any more (#10)
        var found = ctx.FoundBaggage.AsNoTracking()
            .Where(f => !ctx.BaggageMatches.Any(m => m.FoundBaggageId == f.Id && m.Status == BaggageMatchStatus.Confirmed));
        if (request.FoundBaggageId is not null)
            found = found.Where(f => f.Id == request.FoundBaggageId);
        if (request.AirportId is not null)
            found = found.Where(f => f.AirportId == request.AirportId);

        // step 1: candidate pairs (one SQL query with a join)
        var candidates = await (
                from r in reports
                from f in found
                where f.FoundAtUtc >= r.Flight!.DepartureTimeUtc // a bag cannot be found before its flight took off
                      // a pair the employee already decided on (confirmed or rejected) is not suggested again (#10)
                      && !ctx.BaggageMatches.Any(m => m.ReportId == r.Id && m.FoundBaggageId == f.Id)
                      && ((r.TagNumber != null && f.TagNumber == r.TagNumber)
                          || f.FlightId == r.FlightId
                          || f.AirportId == r.Flight!.ArrivalAirportId)
                select new
                {
                    Report = new MatchSuggestionReportDto
                    {
                        Id = r.Id,
                        // a C# method in the last Select: EF runs it after reading the row
                        ReferenceNumber = LostBaggageReportEntity.FormatReferenceNumber(r.Id),
                        PassengerName = r.Passenger!.Firstname + " " + r.Passenger!.Lastname,
                        FlightNumber = r.Flight!.FlightNumber,
                        ArrivalAirportIataCode = r.Flight!.ArrivalAirport!.IataCode,
                        FlightDepartureTimeUtc = r.Flight!.DepartureTimeUtc,
                        TagNumber = r.TagNumber,
                        BaggageType = r.BaggageType,
                        Color = r.Color,
                        Description = r.Description,
                        Status = r.Status,
                        ReportedAtUtc = r.ReportedAtUtc
                    },
                    ReportFlightId = r.FlightId,
                    ReportAirportId = r.Flight!.ArrivalAirportId,
                    Found = new MatchSuggestionFoundDto
                    {
                        Id = f.Id,
                        AirportIataCode = f.Airport!.IataCode,
                        FlightNumber = f.Flight != null ? f.Flight.FlightNumber : null,
                        TagNumber = f.TagNumber,
                        BaggageType = f.BaggageType,
                        Color = f.Color,
                        Description = f.Description,
                        FoundAtUtc = f.FoundAtUtc
                    },
                    FoundFlightId = f.FlightId,
                    FoundAirportId = f.AirportId
                })
            .ToListAsync(ct);

        var minScore = request.MinScore ?? BaggageMatchScorer.DefaultMinScore;

        // step 2: score in C#, best first; Ids keep the order stable for paging
        var suggestions = candidates
            .Select(c =>
            {
                var result = BaggageMatchScorer.Score(
                    new MatchBaggage(c.Report.TagNumber, c.ReportFlightId, c.ReportAirportId, c.Report.BaggageType, c.Report.Color, c.Report.Description),
                    new MatchBaggage(c.Found.TagNumber, c.FoundFlightId, c.FoundAirportId, c.Found.BaggageType, c.Found.Color, c.Found.Description));

                return new ListMatchSuggestionsQueryDto
                {
                    Score = result.Score,
                    Reasons = result.Reasons,
                    Report = c.Report,
                    Found = c.Found
                };
            })
            .Where(s => s.Score >= minScore)
            .OrderByDescending(s => s.Score)
            .ThenBy(s => s.Report.Id)
            .ThenBy(s => s.Found.Id)
            .ToList();

        return PageResult<ListMatchSuggestionsQueryDto>.FromList(suggestions, request.Paging);
    }
}
