namespace Market.Application.Modules.Flights.Airlines.Queries.List;

public sealed class ListAirlinesQueryDto
{
    public required int Id { get; init; }
    public required string IataCode { get; init; }
    public required string Name { get; init; }
}
