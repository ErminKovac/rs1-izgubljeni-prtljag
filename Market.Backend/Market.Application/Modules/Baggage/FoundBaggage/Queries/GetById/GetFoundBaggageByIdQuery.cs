namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.GetById;

public sealed class GetFoundBaggageByIdQuery : IRequest<GetFoundBaggageByIdQueryDto>
{
    public int Id { get; set; }
}
