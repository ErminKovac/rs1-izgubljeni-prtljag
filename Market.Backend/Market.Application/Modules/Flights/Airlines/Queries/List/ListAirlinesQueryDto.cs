namespace Market.Application.Modules.Flights.Airlines.Queries.List;

public sealed class ListAirlinesQueryDto
{
    public required int Id { get; init; }
    public required string IataCode { get; init; }
    public required string Name { get; init; }

    /// <summary>In KM.</summary>
    public required decimal MaxCompensationAmount { get; init; }

    public required int SearchPeriodDays { get; init; }

    /// <summary>An airline with flights cannot be deleted, and its IATA code cannot be changed.</summary>
    public required int FlightsCount { get; init; }
}
