namespace Market.Application.Modules.Flights.Flights.Queries.GetById;

public sealed class GetFlightByIdQuery : IRequest<GetFlightByIdQueryDto>
{
    public int Id { get; set; }
}
