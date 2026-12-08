namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.List;

/// <summary>
/// Paged list of found baggage, newest first. All filters are optional and combined with AND.
/// </summary>
public sealed class ListFoundBaggageQuery : BasePagedQuery<ListFoundBaggageQueryDto>
{
    /// <summary>Search in tag number and description (contains, case-insensitive).</summary>
    public string? Search { get; init; }

    /// <summary>Only baggage found at this airport.</summary>
    public int? AirportId { get; init; }

    /// <summary>Only this kind of baggage.</summary>
    public BaggageType? BaggageType { get; init; }

    /// <summary>Colour contains this text, case-insensitive ("plav" finds "plava" and "tamnoplava").</summary>
    public string? Color { get; init; }

    /// <summary>Found at or after this moment (UTC, inclusive). For one day the client sends its local midnight in UTC.</summary>
    public DateTime? FoundFromUtc { get; init; }

    /// <summary>Found before this moment (UTC, exclusive), e.g. the next local midnight.</summary>
    public DateTime? FoundToUtc { get; init; }
}
