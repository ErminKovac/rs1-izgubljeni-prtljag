namespace Market.Application.Modules.Baggage.Matching.Commands.Decide;

/// <summary>
/// The employee confirms or rejects a suggested pair (#10).
/// Confirm: the report moves to "Matched" (Pronađen). Reject: the pair is not suggested again.
/// </summary>
public sealed class DecideMatchCommand : IRequest<DecideMatchResult>
{
    public int ReportId { get; set; }

    public int FoundBaggageId { get; set; }

    public BaggageMatchStatus Decision { get; set; }

    /// <summary>Short reason. (optional)</summary>
    public string? Note { get; set; }
}

public sealed class DecideMatchResult
{
    public required int Id { get; init; }
    public required BaggageMatchStatus Status { get; init; }
    public required int Score { get; init; }

    /// <summary>Status of the report after the decision (Matched after a confirmation).</summary>
    public required LostBaggageStatus ReportStatus { get; init; }
}
