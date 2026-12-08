namespace Market.Application.Modules.Flights.Airlines.Queries.GetById;

/// <summary>Same shape as one row of the list.</summary>
public sealed class GetAirlineByIdQueryDto
{
    public required int Id { get; init; }
    public required string IataCode { get; init; }
    public required string Name { get; init; }
    public required decimal MaxCompensationAmount { get; init; }
    public required int SearchPeriodDays { get; init; }
    public required int FlightsCount { get; init; }
}
