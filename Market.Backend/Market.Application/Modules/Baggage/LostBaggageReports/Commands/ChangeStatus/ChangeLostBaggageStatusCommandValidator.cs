namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.ChangeStatus;

public sealed class ChangeLostBaggageStatusCommandValidator : AbstractValidator<ChangeLostBaggageStatusCommand>
{
    public ChangeLostBaggageStatusCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan broj.");

        RuleFor(x => x.NewStatus)
            .IsInEnum().WithMessage("Status prijave nije ispravan.");

        RuleFor(x => x.Note)
            .MaximumLength(LostBaggageStatusHistoryEntity.Constraints.NoteMaxLength)
            .WithMessage($"Napomena može imati najviše {LostBaggageStatusHistoryEntity.Constraints.NoteMaxLength} znakova.");
    }
}
