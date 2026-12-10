namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.ListMine;

public sealed class ListMyLostBaggageReportsQueryValidator : AbstractValidator<ListMyLostBaggageReportsQuery>
{
    public ListMyLostBaggageReportsQueryValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().When(x => x.Status is not null)
            .WithMessage("Status prijave nije ispravan.");

        RuleFor(x => x.Search)
            .MaximumLength(100).WithMessage("Pretraga može imati najviše 100 znakova.");
    }
}
