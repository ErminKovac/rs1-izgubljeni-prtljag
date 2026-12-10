namespace Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;

/// <summary>
/// A passenger reports lost baggage (#6). The passenger is the logged-in user and the status
/// is always "Reported" - neither is part of the request.
/// </summary>
public sealed class CreateLostBaggageReportCommand : IRequest<CreateLostBaggageReportResult>
{
    /// <summary>Flight the baggage was checked in for; it must have departed already.</summary>
    public required int FlightId { get; set; }

    /// <summary>Number from the tag stub, e.g. "TK123456" (spaces removed, upper-cased). (optional)</summary>
    public string? TagNumber { get; set; }

    public required BaggageType BaggageType { get; set; }

    public required string Color { get; set; }

    public required string Description { get; set; }
}
