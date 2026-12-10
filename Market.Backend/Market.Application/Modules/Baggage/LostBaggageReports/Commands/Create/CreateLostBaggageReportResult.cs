namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;

/// <summary>
/// What the passenger sees after reporting: the reference number to quote and the status.
/// </summary>
public sealed class CreateLostBaggageReportResult
{
    public required int Id { get; init; }

    /// <summary>e.g. "LB000042"</summary>
    public required string ReferenceNumber { get; init; }

    public required LostBaggageStatus Status { get; init; }

    public required DateTime ReportedAtUtc { get; init; }
}
