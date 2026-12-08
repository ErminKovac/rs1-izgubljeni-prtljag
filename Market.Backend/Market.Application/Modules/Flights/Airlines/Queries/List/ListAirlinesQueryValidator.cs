namespace Market.Application.Modules.Flights.Airlines.Queries.List;

public sealed class ListAirlinesQueryValidator : AbstractValidator<ListAirlinesQuery>
{
    public ListAirlinesQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(AirlineEntity.Constraints.NameMaxLength)
            .WithMessage($"Pretraga može imati najviše {AirlineEntity.Constraints.NameMaxLength} znakova.");
    }
}
