namespace Market.Application.Modules.Baggage.Matching.Commands.Decide;

public sealed class DecideMatchCommandValidator : AbstractValidator<DecideMatchCommand>
{
    public DecideMatchCommandValidator()
    {
        RuleFor(x => x.ReportId).GreaterThan(0).WithMessage("Prijava je obavezna.");
        RuleFor(x => x.FoundBaggageId).GreaterThan(0).WithMessage("Pronađeni prtljag je obavezan.");
        RuleFor(x => x.Decision).IsInEnum().WithMessage("Odluka nije ispravna.");
        RuleFor(x => x.Note)
            .MaximumLength(BaggageMatchEntity.Constraints.NoteMaxLength)
            .WithMessage($"Napomena može imati najviše {BaggageMatchEntity.Constraints.NoteMaxLength} znakova.");
    }
}
