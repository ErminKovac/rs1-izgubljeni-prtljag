namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.ChangeStatus;

public sealed class ChangeLostBaggageStatusCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider clock)
    : IRequestHandler<ChangeLostBaggageStatusCommand>
{
    public async Task Handle(ChangeLostBaggageStatusCommand request, CancellationToken ct)
    {
        var report = await ctx.LostBaggageReports.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
            ?? throw new MarketNotFoundException($"Prijava (ID={request.Id}) nije pronađena.");

        // the rule lives in the entity; here it only becomes a clear 409 instead of an exception
        if (!report.CanChangeTo(request.NewStatus))
            throw new MarketBusinessRuleException("lostBaggage.invalidStatusTransition",
                $"Prijava {LostBaggageReportEntity.FormatReferenceNumber(report.Id)} ne može iz statusa {report.Status} preći u {request.NewStatus}.");

        // status + history row in one call; SaveChanges writes both in one transaction
        report.ChangeStatus(request.NewStatus, currentUser.UserId, clock.GetUtcNow().UtcDateTime, request.Note);

        await ctx.SaveChangesAsync(ct);
    }
}
