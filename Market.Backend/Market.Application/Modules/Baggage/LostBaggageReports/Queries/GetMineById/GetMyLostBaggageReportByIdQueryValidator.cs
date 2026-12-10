namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;

public sealed class GetMyLostBaggageReportByIdQueryValidator : AbstractValidator<GetMyLostBaggageReportByIdQuery>
{
    public GetMyLostBaggageReportByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan broj.");
    }
}
