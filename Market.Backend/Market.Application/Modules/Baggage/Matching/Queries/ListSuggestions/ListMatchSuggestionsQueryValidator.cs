namespace Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;

public sealed class ListMatchSuggestionsQueryValidator : AbstractValidator<ListMatchSuggestionsQuery>
{
    public ListMatchSuggestionsQueryValidator()
    {
        RuleFor(x => x.MinScore)
            .InclusiveBetween(0, 100).When(x => x.MinScore is not null)
            .WithMessage("Minimalna ocjena mora biti između 0 i 100.");
    }
}
