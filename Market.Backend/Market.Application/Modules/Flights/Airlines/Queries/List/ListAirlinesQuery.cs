namespace Market.Application.Modules.Flights.Airlines.Queries.List;

/// <summary>
/// List of airlines: the admin page (issue #3) and the airline dropdown/filter on the flight pages (issue #4).
/// </summary>
public sealed class ListAirlinesQuery : BasePagedQuery<ListAirlinesQueryDto>
{
    /// <summary>Search by name or IATA code (contains, case-insensitive). (optional)</summary>
    public string? Search { get; init; }

    /// <summary>true = only airlines that have flights, false = only airlines without flights. (optional)</summary>
    public bool? HasFlights { get; init; }
}
