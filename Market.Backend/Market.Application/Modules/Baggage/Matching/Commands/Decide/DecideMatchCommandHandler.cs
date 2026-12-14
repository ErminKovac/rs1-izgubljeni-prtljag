namespace Market.Application.Modules.Baggage.Matching.Commands.Decide;

public sealed class DecideMatchCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<DecideMatchCommand, DecideMatchResult>
{
    public async Task<DecideMatchResult> Handle(DecideMatchCommand request, CancellationToken ct)
    {
        var employeeId = currentUser.UserId
            ?? throw new MarketUnauthorizedException("Korisnik nije prijavljen.");

        var report = await ctx.LostBaggageReports
            .Include(r => r.Flight)
            .FirstOrDefaultAsync(r => r.Id == request.ReportId, ct)
            ?? throw new MarketNotFoundException($"Prijava (ID={request.ReportId}) nije pronađena.");

        var found = await ctx.FoundBaggage
            .FirstOrDefaultAsync(f => f.Id == request.FoundBaggageId, ct)
            ?? throw new MarketNotFoundException($"Pronađeni prtljag (ID={request.FoundBaggageId}) nije pronađen.");

        var reference = LostBaggageReportEntity.FormatReferenceNumber(report.Id);

        // one decision per pair (the employee sees the pair only while it has no decision)
        if (await ctx.BaggageMatches.AnyAsync(m => m.ReportId == report.Id && m.FoundBaggageId == found.Id, ct))
            throw new MarketBusinessRuleException("match.alreadyDecided",
                $"O ovom paru (prijava {reference}) je već odlučeno.");

        if (request.Decision == BaggageMatchStatus.Confirmed)
        {
            // only a report that is still looked for can be matched (Reported/Searching → Matched)
            if (!report.CanChangeTo(LostBaggageStatus.Matched))
                throw new MarketBusinessRuleException("match.reportNotOpen",
                    $"Prijava {reference} nije otvorena za poklapanje.");

            // #10 rule 2: one found item → at most one confirmed match
            if (await ctx.BaggageMatches.AnyAsync(m => m.FoundBaggageId == found.Id && m.Status == BaggageMatchStatus.Confirmed, ct))
                throw new MarketBusinessRuleException("match.foundAlreadyMatched",
                    "Ovaj pronađeni prtljag je već potvrđen za drugu prijavu.");
        }

        var now = clock.GetUtcNow().UtcDateTime;

        // the score at the moment of the decision, computed by the same rules as the suggestion list (#9)
        var score = BaggageMatchScorer.Score(
            new MatchBaggage(report.TagNumber, report.FlightId, report.Flight!.ArrivalAirportId, report.BaggageType, report.Color, report.Description),
            new MatchBaggage(found.TagNumber, found.FlightId, found.AirportId, found.BaggageType, found.Color, found.Description)).Score;

        var match = new BaggageMatchEntity
        {
            ReportId = report.Id,
            FoundBaggageId = found.Id,
            Status = request.Decision,
            Score = score,
            DecidedById = employeeId,
            DecidedAtUtc = now,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
        };
        ctx.BaggageMatches.Add(match);

        // #10 rule 3: a confirmation moves the report to "Matched"; the history row is written by the entity (#11)
        if (request.Decision == BaggageMatchStatus.Confirmed)
            report.ChangeStatus(LostBaggageStatus.Matched, employeeId, now, match.Note ?? "Pronađen prtljag je potvrđen kao vaš.");

        // match + status + history in ONE SaveChanges = one transaction: all or nothing
        await ctx.SaveChangesAsync(ct);

        return new DecideMatchResult
        {
            Id = match.Id,
            Status = match.Status,
            Score = match.Score,
            ReportStatus = report.Status
        };
    }
}
