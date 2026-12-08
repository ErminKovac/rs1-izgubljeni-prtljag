using Market.Application.Modules.Flights.Flights.Common;

namespace Market.Application.Modules.Flights.Flights.Commands.Update;

public sealed class UpdateFlightCommandValidator : AbstractValidator<UpdateFlightCommand>
{
    public UpdateFlightCommandValidator(IAppDbContext ctx)
    {
        // Same rules as CreateFlightCommandValidator, plus the id from the route.
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => FlightEntity.NormalizeFlightNumber(x.FlightNumber))
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Broj leta je obavezan.")
            .Matches(FlightEntity.Constraints.FlightNumberPattern)
                .WithMessage("Broj leta mora imati oznaku aviokompanije (2 znaka) i 1-4 cifre, npr. TK1022.")
            .OverridePropertyName(nameof(UpdateFlightCommand.FlightNumber));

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

        // Issue #27: the same flight number must not fly twice on the same day. Unlike the rules above, this one reads
        // the database (an exception to the rule in ValidationBehavior): the error belongs to one field, so it is
        // returned as a 400 field error on FlightNumber and the form shows it under that field.
        // The form checks the same thing while the user types (GET /Flights/check-number).
        RuleFor(x => FlightEntity.NormalizeFlightNumber(x.FlightNumber))
            .MustAsync(async (cmd, number, ct) =>
                !FlightRules.CanCheckNumber(number, cmd.DepartureTimeUtc) // format/time errors are reported above
                || !await FlightRules.IsFlightNumberTakenAsync(ctx, number, cmd.DepartureTimeUtc, cmd.Id, ct))
                .WithMessage(cmd => FlightRules.FlightNumberTakenMessage(
                    FlightEntity.NormalizeFlightNumber(cmd.FlightNumber), cmd.DepartureTimeUtc))
                .WithErrorCode("flight.numberTaken")
            .OverridePropertyName(nameof(UpdateFlightCommand.FlightNumber));
    }
}
