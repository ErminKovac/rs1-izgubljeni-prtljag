namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Delete;

public sealed class DeleteFoundBaggageCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
