namespace Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;

/// <summary>
/// Suggested pairs "lost report ↔ found item", best score first (#9). Only for staff.
/// All filters are optional.
/// </summary>
public sealed class ListMatchSuggestionsQuery : BasePagedQuery<ListMatchSuggestionsQueryDto>
{
    /// <summary>Only suggestions for this report.</summary>
    public int? ReportId { get; init; }

    /// <summary>Only suggestions for this found item.</summary>
    public int? FoundBaggageId { get; init; }

    /// <summary>Only items found at this airport (an employee works at one airport).</summary>
    public int? AirportId { get; init; }

    /// <summary>Lowest score to show, 0-100 (default 30).</summary>
    public int? MinScore { get; init; }
}
