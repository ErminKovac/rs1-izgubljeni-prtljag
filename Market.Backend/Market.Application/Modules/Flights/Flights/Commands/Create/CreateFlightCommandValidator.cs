namespace Market.Application.Modules.Flights.Flights.Commands.Create;

public sealed class CreateFlightCommandValidator : AbstractValidator<CreateFlightCommand>
{
    public CreateFlightCommandValidator()
    {
        // Only the request itself is checked here (no database access, see ValidationBehavior).
        // Whether the airline and airports exist, the airline code prefix and duplicates are checked by the handler.
        RuleFor(x => FlightEntity.NormalizeFlightNumber(x.FlightNumber))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Broj leta je obavezan.")
            .Matches(FlightEntity.Constraints.FlightNumberPattern)
                .WithMessage("Broj leta mora imati oznaku aviokompanije (2 znaka) i 1-4 cifre, npr. TK1022.")
            .OverridePropertyName(nameof(CreateFlightCommand.FlightNumber));

        RuleFor(x => x.AirlineId)
            .GreaterThan(0).WithMessage("Aviokompanija je obavezna.");

        RuleFor(x => x.DepartureAirportId)
            .GreaterThan(0).WithMessage("Polazni aerodrom je obavezan.");

        // Rule of issue #4: departure and arrival airport are different.
        RuleFor(x => x.ArrivalAirportId)
            .Cascade(CascadeMode.Stop)
            .GreaterThan(0).WithMessage("Dolazni aerodrom je obavezan.")
            .NotEqual(x => x.DepartureAirportId).WithMessage("Dolazni aerodrom mora biti različit od polaznog.");

        RuleFor(x => x.DepartureTimeUtc)
            .NotEmpty().WithMessage("Vrijeme polaska je obavezno.");

        // Rule of issue #4: arrival is after departure (and the flight is not unrealistically long).
        RuleFor(x => x.ArrivalTimeUtc)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Vrijeme dolaska je obavezno.")
            .GreaterThan(x => x.DepartureTimeUtc).WithMessage("Vrijeme dolaska mora biti nakon vremena polaska.")
            .Must((cmd, arrival) => arrival - cmd.DepartureTimeUtc <= TimeSpan.FromHours(FlightEntity.Constraints.MaxDurationHours))
                .WithMessage($"Let ne može trajati duže od {FlightEntity.Constraints.MaxDurationHours} sata.");
    }
}
