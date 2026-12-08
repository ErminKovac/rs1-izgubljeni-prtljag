namespace Market.Application.Modules.Flights.Flights.Queries.List;

public sealed class ListFlightsQueryValidator : AbstractValidator<ListFlightsQuery>
{
    public ListFlightsQueryValidator()
    {
        RuleFor(x => x.DepartureToUtc)
            .GreaterThan(x => x.DepartureFromUtc)
            .When(x => x.DepartureFromUtc is not null && x.DepartureToUtc is not null)
            .WithMessage("Kraj perioda mora biti nakon početka.");
    }
}
