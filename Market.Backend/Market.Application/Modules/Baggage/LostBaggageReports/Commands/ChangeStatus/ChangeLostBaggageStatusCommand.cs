using System.Text.Json.Serialization;

namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.ChangeStatus;

/// <summary>
/// Staff move a report to the next status (#11). Every change is written to the status history.
/// Later issues (matching #10, delivery #13, scheduler #14) change the status through the same entity method.
/// </summary>
public sealed class ChangeLostBaggageStatusCommand : IRequest
{
    /// <summary>Report id, taken from the route.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public LostBaggageStatus NewStatus { get; set; }

    /// <summary>Short reason shown in the history. (optional)</summary>
    public string? Note { get; set; }
}
