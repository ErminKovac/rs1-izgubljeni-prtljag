namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.ListMine;

/// <summary>
/// Paged list of the logged-in passenger's own reports, newest first.
/// There is no PassengerId here on purpose: the passenger always comes from the token.
/// </summary>
public sealed class ListMyLostBaggageReportsQuery : BasePagedQuery<ListMyLostBaggageReportsQueryDto>
{
    /// <summary>Only reports in this status.</summary>
    public LostBaggageStatus? Status { get; init; }

    /// <summary>Reference number (LB000042), tag number or text from the description.</summary>
    public string? Search { get; init; }
}
