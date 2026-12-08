namespace Market.Application.Modules.Flights.Flights.Commands.Delete;

public sealed class DeleteFlightCommand : IRequest<Unit>
{
    public required int Id { get; set; }
}
