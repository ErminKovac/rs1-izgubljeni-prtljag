namespace Market.Application.Modules.Flights.Flights.Queries.List;

/// <summary>
/// Paged list of flights with filters (all optional, combined with AND).
/// </summary>
public sealed class ListFlightsQuery : BasePagedQuery<ListFlightsQueryDto>
{
    /// <summary>Search by flight number (contains; spaces and case are ignored, "tk 10" finds "TK1022").</summary>
    public string? Search { get; init; }

    /// <summary>Only flights of this airline.</summary>
    public int? AirlineId { get; init; }

    /// <summary>Only flights that depart from OR arrive at this airport.</summary>
    public int? AirportId { get; init; }

    /// <summary>
    /// Only flights departing at or after this moment (UTC, inclusive).
    /// For "flights on a date" the client sends the start of that day in its own time zone, converted to UTC.
    /// </summary>
    public DateTime? DepartureFromUtc { get; init; }

    /// <summary>Only flights departing before this moment (UTC, exclusive), e.g. the start of the next day.</summary>
    public DateTime? DepartureToUtc { get; init; }
}
