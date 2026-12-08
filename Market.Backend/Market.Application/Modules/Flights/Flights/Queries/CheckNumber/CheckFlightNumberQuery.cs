namespace Market.Application.Modules.Flights.Flights.Queries.CheckNumber;

/// <summary>
/// Issue #27: the flight form asks while the user types whether the flight number is already used on that day.
/// </summary>
public sealed class CheckFlightNumberQuery : IRequest<CheckFlightNumberQueryDto>
{
    /// <summary>The number as the user typed it ("tk 1022" is normalized to "TK1022").</summary>
    public string FlightNumber { get; set; } = string.Empty;

    /// <summary>Departure time from the form; only its UTC day matters.</summary>
    public DateTime DepartureTimeUtc { get; set; }

    /// <summary>The flight being edited, so it is not reported as a duplicate of itself.</summary>
    public int? ExcludeFlightId { get; set; }
}
