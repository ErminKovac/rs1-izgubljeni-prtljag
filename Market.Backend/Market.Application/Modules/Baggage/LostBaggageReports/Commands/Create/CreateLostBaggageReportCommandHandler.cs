namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;

public sealed class CreateLostBaggageReportCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<CreateLostBaggageReportCommand, CreateLostBaggageReportResult>
{
    public async Task<CreateLostBaggageReportResult> Handle(CreateLostBaggageReportCommand request, CancellationToken ct)
    {
        // The passenger is whoever is logged in - a request can never report baggage in someone else's name.
        var passengerId = currentUser.UserId
            ?? throw new MarketUnauthorizedException("Korisnik nije prijavljen.");

        var now = clock.GetUtcNow().UtcDateTime;

        var flight = await ctx.Flights
            .Where(x => x.Id == request.FlightId)
            .Select(x => new { x.FlightNumber, x.DepartureTimeUtc })
            .FirstOrDefaultAsync(ct)
            ?? throw new MarketNotFoundException($"Let (ID={request.FlightId}) nije pronađen.");

        // Baggage cannot get lost on a flight that has not taken off yet.
        if (flight.DepartureTimeUtc > now)
            throw new MarketBusinessRuleException("lostBaggage.flightNotDeparted",
                $"Let {flight.FlightNumber} još nije poletio, pa prtljag s njega ne može biti prijavljen kao izgubljen.");

        var tagNumber = BaggageTag.Normalize(request.TagNumber);

        // The same bag (same tag on the same flight) is reported only once by the same passenger.
        // Without a tag we cannot tell two bags apart, so a second report is allowed (e.g. two suitcases).
        if (tagNumber is not null && await ctx.LostBaggageReports.AnyAsync(
                r => r.PassengerId == passengerId && r.FlightId == request.FlightId && r.TagNumber == tagNumber, ct))
            throw new MarketBusinessRuleException("lostBaggage.duplicate",
                $"Prtljag s oznakom {tagNumber} s leta {flight.FlightNumber} ste već prijavili.");

        var report = new LostBaggageReportEntity
        {
            PassengerId = passengerId,
            FlightId = request.FlightId,
            TagNumber = tagNumber,
            BaggageType = request.BaggageType,
            Color = request.Color.Trim(),
            Description = request.Description.Trim()
        };
        // status Reported + the first history row (#11), both in one place in the entity
        report.MarkReported(passengerId, now);

        ctx.LostBaggageReports.Add(report);
        await ctx.SaveChangesAsync(ct);

        return new CreateLostBaggageReportResult
        {
            Id = report.Id,
            ReferenceNumber = LostBaggageReportEntity.FormatReferenceNumber(report.Id),
            Status = report.Status,
            ReportedAtUtc = report.ReportedAtUtc
        };
    }
}
