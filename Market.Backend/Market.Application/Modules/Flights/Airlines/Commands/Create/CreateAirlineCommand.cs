namespace Market.Application.Modules.Flights.Airlines.Commands.Create;

public sealed class CreateAirlineCommand : IRequest<int>
{
    /// <summary>IATA designator, e.g. "TK" (case-insensitive, stored in upper case).</summary>
    public required string IataCode { get; set; }

    /// <summary>Display name, e.g. "Turkish Airlines".</summary>
    public required string Name { get; set; }

    /// <summary>Highest compensation for one lost baggage claim, in KM.</summary>
    public required decimal MaxCompensationAmount { get; set; }

    /// <summary>Days the airline searches for delayed baggage before it is declared lost.</summary>
    public required int SearchPeriodDays { get; set; }
}
