namespace Market.Application.Modules.Flights.Airlines.Commands.Delete;

public sealed class DeleteAirlineCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
