namespace Market.Application.Modules.Flights.Flights.Queries.CheckNumber;

public sealed class CheckFlightNumberQueryValidator : AbstractValidator<CheckFlightNumberQuery>
{
    public CheckFlightNumberQueryValidator()
    {
        // The form calls this only for a well-formed number, so a bad format here is a bad request (400).
        RuleFor(x => FlightEntity.NormalizeFlightNumber(x.FlightNumber))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Broj leta je obavezan.")
            .Matches(FlightEntity.Constraints.FlightNumberPattern)
                .WithMessage("Broj leta mora imati oznaku aviokompanije (2 znaka) i 1-4 cifre, npr. TK1022.")
            .OverridePropertyName(nameof(CheckFlightNumberQuery.FlightNumber));

        RuleFor(x => x.DepartureTimeUtc)
            .NotEmpty().WithMessage("Vrijeme polaska je obavezno.");

        RuleFor(x => x.ExcludeFlightId)
            .GreaterThan(0).When(x => x.ExcludeFlightId.HasValue);
    }
}
