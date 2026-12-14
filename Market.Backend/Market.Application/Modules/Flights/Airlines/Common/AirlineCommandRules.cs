namespace Market.Application.Modules.Flights.Airlines.Common;

/// <summary>
/// The four fields are the same in create and update, so their validation rules are written once
/// (an extension method on the rule builder of each validator).
/// </summary>
public static class AirlineCommandRules
{
    public static void AddAirlineFieldRules<T>(
        this AbstractValidator<T> validator,
        Func<T, string> iataCode,
        Func<T, string> name,
        Func<T, decimal> maxCompensationAmount,
        Func<T, int> searchPeriodDays)
    {
        validator.RuleFor(x => AirlineEntity.NormalizeIataCode(iataCode(x)))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("IATA oznaka je obavezna.")
            .Matches(AirlineEntity.Constraints.IataCodePattern)
                .WithMessage("IATA oznaka aviokompanije ima tačno 2 znaka (slova ili cifre), npr. TK ili W6.")
            .OverridePropertyName("IataCode");

        validator.RuleFor(x => name(x))
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n)).WithMessage("Naziv je obavezan.")
            .MaximumLength(AirlineEntity.Constraints.NameMaxLength)
                .WithMessage($"Naziv može imati najviše {AirlineEntity.Constraints.NameMaxLength} znakova.")
            .OverridePropertyName("Name");

        validator.RuleFor(x => maxCompensationAmount(x))
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0).WithMessage("Maksimalni iznos odštete mora biti veći od 0.")
            .LessThanOrEqualTo(AirlineEntity.Constraints.MaxCompensationAmountLimit)
                .WithMessage($"Maksimalni iznos odštete može biti najviše {AirlineEntity.Constraints.MaxCompensationAmountLimit:N0} KM.")
            .PrecisionScale(18, 2, true).WithMessage("Iznos može imati najviše 2 decimale.")
            .OverridePropertyName("MaxCompensationAmount");

        validator.RuleFor(x => searchPeriodDays(x))
            .InclusiveBetween(AirlineEntity.Constraints.SearchPeriodDaysMin, AirlineEntity.Constraints.SearchPeriodDaysMax)
                .WithMessage($"Rok potrage mora biti između {AirlineEntity.Constraints.SearchPeriodDaysMin} i {AirlineEntity.Constraints.SearchPeriodDaysMax} dana.")
            .OverridePropertyName("SearchPeriodDays");
    }
}
