namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.List;

public sealed class ListFoundBaggageQueryValidator : AbstractValidator<ListFoundBaggageQuery>
{
    public ListFoundBaggageQueryValidator()
    {
        RuleFor(x => x.BaggageType)
            .IsInEnum().When(x => x.BaggageType is not null)
            .WithMessage("Vrsta prtljaga nije ispravna.");

        RuleFor(x => x.FoundToUtc)
            .GreaterThan(x => x.FoundFromUtc)
            .When(x => x.FoundFromUtc is not null && x.FoundToUtc is not null)
            .WithMessage("Kraj perioda mora biti nakon početka.");
    }
}
