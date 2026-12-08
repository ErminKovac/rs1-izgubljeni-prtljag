namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Create;

public sealed class CreateFoundBaggageCommandValidator : AbstractValidator<CreateFoundBaggageCommand>
{
    /// <summary>A small allowance for a client clock that is a few minutes ahead of the server.</summary>
    private static readonly TimeSpan ClockTolerance = TimeSpan.FromMinutes(5);

    public CreateFoundBaggageCommandValidator(TimeProvider clock)
    {
        // Only the request is checked here (no database, see ValidationBehavior); TimeProvider is not the database,
        // it only says what time it is (in tests a FakeTimeProvider sets that time).
        RuleFor(x => x.AirportId)
            .GreaterThan(0).WithMessage("Aerodrom je obavezan.");

        RuleFor(x => x.FlightId)
            .GreaterThan(0).When(x => x.FlightId is not null).WithMessage("Neispravan let.");

        RuleFor(x => FoundBaggageEntity.NormalizeTagNumber(x.TagNumber))
            .Matches(FoundBaggageEntity.Constraints.TagNumberPattern)
                .WithMessage("Oznaka prtljaga ima 6-10 slova ili cifara, npr. TK123456.")
            .When(x => FoundBaggageEntity.NormalizeTagNumber(x.TagNumber) is not null)
            .OverridePropertyName(nameof(CreateFoundBaggageCommand.TagNumber));

        RuleFor(x => x.BaggageType)
            .IsInEnum().WithMessage("Vrsta prtljaga nije ispravna.");

        RuleFor(x => x.Color)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Boja je obavezna.")
            .MaximumLength(FoundBaggageEntity.Constraints.ColorMaxLength)
                .WithMessage($"Boja može imati najviše {FoundBaggageEntity.Constraints.ColorMaxLength} znakova.");

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Opis je obavezan.")
            .MaximumLength(FoundBaggageEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {FoundBaggageEntity.Constraints.DescriptionMaxLength} znakova.");

        RuleFor(x => x.FoundAtUtc)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Vrijeme pronalaska je obavezno.")
            .Must(foundAt => foundAt <= clock.GetUtcNow().UtcDateTime + ClockTolerance)
                .WithMessage("Vrijeme pronalaska ne može biti u budućnosti.");
    }
}
