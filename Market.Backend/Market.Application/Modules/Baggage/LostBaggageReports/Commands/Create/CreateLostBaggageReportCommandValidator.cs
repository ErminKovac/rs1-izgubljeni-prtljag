namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;

/// <summary>
/// Checks only the request (no database, see ValidationBehavior).
/// Rules that need the database (flight exists, has departed, duplicate) are in the handler.
/// </summary>
public sealed class CreateLostBaggageReportCommandValidator : AbstractValidator<CreateLostBaggageReportCommand>
{
    public CreateLostBaggageReportCommandValidator()
    {
        RuleFor(x => x.FlightId)
            .GreaterThan(0).WithMessage("Let je obavezan.");

        RuleFor(x => BaggageTag.Normalize(x.TagNumber))
            .Matches(BaggageTag.Pattern)
                .WithMessage("Oznaka prtljaga ima 6-10 slova ili cifara, npr. TK123456.")
            .When(x => BaggageTag.Normalize(x.TagNumber) is not null)
            .OverridePropertyName(nameof(CreateLostBaggageReportCommand.TagNumber));

        RuleFor(x => x.BaggageType)
            .IsInEnum().WithMessage("Vrsta prtljaga nije ispravna.");

        RuleFor(x => x.Color)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Boja je obavezna.")
            .MaximumLength(LostBaggageReportEntity.Constraints.ColorMaxLength)
                .WithMessage($"Boja može imati najviše {LostBaggageReportEntity.Constraints.ColorMaxLength} znakova.");

        RuleFor(x => x.Description)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Opis je obavezan.")
            .MaximumLength(LostBaggageReportEntity.Constraints.DescriptionMaxLength)
                .WithMessage($"Opis može imati najviše {LostBaggageReportEntity.Constraints.DescriptionMaxLength} znakova.");
    }
}
