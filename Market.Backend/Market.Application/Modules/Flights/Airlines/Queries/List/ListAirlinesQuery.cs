namespace Market.Application.Modules.Flights.Airlines.Queries.List;

/// <summary>
/// Read-only list of airlines (for the airline dropdown and filter on the flight pages).
/// Create/update/delete of airlines is issue #3.
/// </summary>
public sealed class ListAirlinesQuery : BasePagedQuery<ListAirlinesQueryDto>
{
    /// <summary>Search by name or IATA code (contains, case-insensitive). (optional)</summary>
    public string? Search { get; init; }
}
