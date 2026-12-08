using Market.Domain.Common;
using Market.Domain.Entities.Locations;

namespace Market.Domain.Entities.Flights;

/// <summary>
/// One scheduled flight, e.g. TK1022 Sarajevo (SJJ) → Istanbul (IST) on 15.12.2026. at 10:40.
/// A passenger's lost baggage report points to the flight the bag was checked in for.
/// </summary>
public class FlightEntity : BaseEntity
{
    /// <summary>
    /// Flight number in upper case without spaces: airline IATA code + 1-4 digits + optional letter,
    /// e.g. "TK1022", "OS738", "W64321A".
    /// </summary>
    public string FlightNumber { get; set; } = string.Empty;

    /// <summary>
    /// Identifier of the airline that operates the flight.
    /// </summary>
    public int AirlineId { get; set; }

    /// <summary>
    /// Navigation reference to the airline.
    /// </summary>
    public AirlineEntity? Airline { get; set; }

    /// <summary>
    /// Identifier of the airport the flight departs from.
    /// </summary>
    public int DepartureAirportId { get; set; }

    /// <summary>
    /// Navigation reference to the departure airport.
    /// </summary>
    public AirportEntity? DepartureAirport { get; set; }

    /// <summary>
    /// Identifier of the airport the flight arrives at (never the same as the departure airport).
    /// </summary>
    public int ArrivalAirportId { get; set; }

    /// <summary>
    /// Navigation reference to the arrival airport.
    /// </summary>
    public AirportEntity? ArrivalAirport { get; set; }

    /// <summary>
    /// Scheduled departure time (UTC).
    /// </summary>
    public DateTime DepartureTimeUtc { get; set; }

    /// <summary>
    /// Scheduled arrival time (UTC), always after <see cref="DepartureTimeUtc"/>.
    /// </summary>
    public DateTime ArrivalTimeUtc { get; set; }

    /// <summary>
    /// Brings a flight number to the stored form: no spaces, upper case ("tk 1022" → "TK1022").
    /// Used by the validators (before the format check) and by the handlers (before saving and searching).
    /// </summary>
    public static string NormalizeFlightNumber(string? flightNumber)
        => string.Concat((flightNumber ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();

    /// <summary>
    /// Single source of truth for technical/business constraints.
    /// Used in validators and EF configuration.
    /// </summary>
    public static class Constraints
    {
        /// <summary>2 (airline code) + 4 digits + 1 optional letter.</summary>
        public const int FlightNumberMaxLength = 7;

        /// <summary>
        /// Airline code (2 letters/digits), 1-4 digits and an optional letter, e.g. "TK1022", "W64321A".
        /// The value is checked after spaces are removed and letters are upper-cased.
        /// </summary>
        public const string FlightNumberPattern = "^[A-Z0-9]{2}[0-9]{1,4}[A-Z]?$";

        /// <summary>
        /// The longest scheduled flights in the world take about 19 hours, so a longer flight is a typing error.
        /// </summary>
        public const int MaxDurationHours = 24;
    }
}
