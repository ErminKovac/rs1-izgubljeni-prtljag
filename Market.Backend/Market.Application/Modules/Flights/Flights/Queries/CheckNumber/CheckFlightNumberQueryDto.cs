namespace Market.Application.Modules.Flights.Flights.Queries.CheckNumber;

public sealed class CheckFlightNumberQueryDto
{
    /// <summary>The normalized number that was checked, e.g. "TK1022".</summary>
    public required string FlightNumber { get; init; }

    /// <summary>True when another flight with this number departs on the same UTC day.</summary>
    public required bool IsTaken { get; init; }
}
