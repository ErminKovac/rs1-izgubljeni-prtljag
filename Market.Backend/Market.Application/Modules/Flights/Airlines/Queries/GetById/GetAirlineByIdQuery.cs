namespace Market.Application.Modules.Flights.Airlines.Queries.GetById;

public sealed class GetAirlineByIdQuery : IRequest<GetAirlineByIdQueryDto>
{
    public int Id { get; set; }
}
