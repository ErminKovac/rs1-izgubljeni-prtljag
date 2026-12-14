namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;

public sealed class GetMyLostBaggageReportByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyLostBaggageReportByIdQuery, GetMyLostBaggageReportByIdQueryDto>
{
    public async Task<GetMyLostBaggageReportByIdQueryDto> Handle(GetMyLostBaggageReportByIdQuery request, CancellationToken ct)
    {
        var passengerId = currentUser.UserId
            ?? throw new MarketUnauthorizedException("Korisnik nije prijavljen.");

        // Owner check is part of the query: someone else's report looks exactly like a missing one (404),
        // so guessing ids tells nothing about other passengers' reports.
        var report = await ctx.LostBaggageReports
            .AsNoTracking()
            .Where(x => x.Id == request.Id && x.PassengerId == passengerId)
            .Select(x => new GetMyLostBaggageReportByIdQueryDto
            {
                Id = x.Id,
                ReferenceNumber = LostBaggageReportEntity.FormatReferenceNumber(x.Id),
                FlightId = x.FlightId,
                FlightNumber = x.Flight!.FlightNumber,
                AirlineName = x.Flight!.Airline!.Name,
                DepartureAirportIataCode = x.Flight!.DepartureAirport!.IataCode,
                DepartureAirportName = x.Flight!.DepartureAirport!.Name,
                ArrivalAirportIataCode = x.Flight!.ArrivalAirport!.IataCode,
                ArrivalAirportName = x.Flight!.ArrivalAirport!.Name,
                FlightDepartureTimeUtc = x.Flight!.DepartureTimeUtc,
                FlightArrivalTimeUtc = x.Flight!.ArrivalTimeUtc,
                TagNumber = x.TagNumber,
                BaggageType = x.BaggageType,
                Color = x.Color,
                Description = x.Description,
                Status = x.Status,
                ReportedAtUtc = x.ReportedAtUtc,
                // EF turns this into a second query over LostBaggageStatusHistory (one per report, not per row)
                StatusHistory = x.StatusHistory
                    .OrderBy(h => h.ChangedAtUtc)
                    .ThenBy(h => h.Id)
                    .Select(h => new LostBaggageStatusHistoryItemDto
                    {
                        OldStatus = h.OldStatus,
                        NewStatus = h.NewStatus,
                        ChangedAtUtc = h.ChangedAtUtc,
                        ChangedBy = h.ChangedById == null ? StatusChangedBy.System
                            : h.ChangedById == passengerId ? StatusChangedBy.Passenger
                            : StatusChangedBy.Staff,
                        Note = h.Note
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

        if (report is null)
            throw new MarketNotFoundException($"Prijava (ID={request.Id}) nije pronađena.");

        return report;
    }
}
