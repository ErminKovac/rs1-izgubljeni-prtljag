namespace Market.Application.Modules.Baggage.FoundBaggage.Common;

/// <summary>
/// Found baggage rules that need the database. Create and update check the same things,
/// so they are written once here (same idea as FlightRules).
/// </summary>
public static class FoundBaggageRules
{
    /// <summary>
    /// Throws when the found baggage cannot be saved:
    /// <list type="bullet">
    /// <item>the airport or the flight does not exist → <see cref="MarketNotFoundException"/> (404)</item>
    /// <item>the flight neither departs from nor arrives at the airport where the baggage was found
    /// → <see cref="MarketBusinessRuleException"/> (409)</item>
    /// </list>
    /// </summary>
    public static async Task EnsureValidAsync(IAppDbContext ctx, int airportId, int? flightId, CancellationToken ct)
    {
        if (!await ctx.Airports.AnyAsync(x => x.Id == airportId, ct))
            throw new MarketNotFoundException($"Aerodrom (ID={airportId}) nije pronađen.");

        if (flightId is null)
            return;

        var flight = await ctx.Flights
            .Where(x => x.Id == flightId)
            .Select(x => new { x.FlightNumber, x.DepartureAirportId, x.ArrivalAirportId })
            .FirstOrDefaultAsync(ct);

        if (flight is null)
            throw new MarketNotFoundException($"Let (ID={flightId}) nije pronađen.");

        // A bag can only be found at an airport its flight touched (it arrived with the flight or never left).
        if (flight.DepartureAirportId != airportId && flight.ArrivalAirportId != airportId)
            throw new MarketBusinessRuleException("foundBaggage.flightAirport",
                $"Let {flight.FlightNumber} ne polijeće niti slijeće na odabrani aerodrom.");
    }
}
