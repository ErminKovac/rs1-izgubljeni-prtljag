namespace Market.Application.Modules.Flights.Flights.Common;

/// <summary>
/// Flight rules that need the database. Create and update check exactly the same things,
/// so the checks are written once here instead of being copied into both handlers.
/// </summary>
public static class FlightRules
{
    /// <summary>
    /// Throws when the flight cannot be saved:
    /// <list type="bullet">
    /// <item>airline or one of the airports does not exist → <see cref="MarketNotFoundException"/> (404)</item>
    /// <item>the flight number does not start with the airline's IATA code → <see cref="MarketBusinessRuleException"/> (409)</item>
    /// <item>the same flight number already departs on the same (UTC) day → <see cref="MarketConflictException"/> (409)</item>
    /// </list>
    /// </summary>
    /// <param name="flightId">Id of the flight being updated (it is skipped in the duplicate check); null when creating.</param>
    /// <param name="flightNumber">Already normalized flight number (see <see cref="FlightEntity.NormalizeFlightNumber"/>).</param>
    public static async Task EnsureValidAsync(
        IAppDbContext ctx,
        int? flightId,
        string flightNumber,
        int airlineId,
        int departureAirportId,
        int arrivalAirportId,
        DateTime departureTimeUtc,
        CancellationToken ct)
    {
        var airlineCode = await ctx.Airlines
            .Where(x => x.Id == airlineId)
            .Select(x => x.IataCode)
            .FirstOrDefaultAsync(ct);

        if (airlineCode is null)
            throw new MarketNotFoundException($"Aviokompanija (ID={airlineId}) nije pronađena.");

        if (!await ctx.Airports.AnyAsync(x => x.Id == departureAirportId, ct))
            throw new MarketNotFoundException($"Polazni aerodrom (ID={departureAirportId}) nije pronađen.");

        if (!await ctx.Airports.AnyAsync(x => x.Id == arrivalAirportId, ct))
            throw new MarketNotFoundException($"Dolazni aerodrom (ID={arrivalAirportId}) nije pronađen.");

        // A flight number always starts with the designator of the airline that operates it (TK1022 → Turkish Airlines).
        if (!flightNumber.StartsWith(airlineCode, StringComparison.Ordinal))
            throw new MarketBusinessRuleException("flight.airlinePrefix",
                $"Broj leta {flightNumber} ne pripada odabranoj aviokompaniji: mora počinjati oznakom {airlineCode}.");

        // The same flight number flies every day, but only once a day.
        var dayStart = departureTimeUtc.Date;
        var dayEnd = dayStart.AddDays(1);

        var duplicate = await ctx.Flights.AnyAsync(x =>
            x.Id != flightId
            && x.FlightNumber == flightNumber
            && x.DepartureTimeUtc >= dayStart
            && x.DepartureTimeUtc < dayEnd, ct);

        if (duplicate)
            throw new MarketConflictException(
                $"Let {flightNumber} već postoji na dan {dayStart:dd.MM.yyyy.} (UTC).");
    }
}
