using Market.Domain.Common;

namespace Market.Domain.Entities.Flights;

/// <summary>
/// Represents an airline, e.g. "Turkish Airlines" (TK).
/// Issue #4 added the table and seed data (every flight belongs to an airline); issue #3 adds the admin CRUD.
/// </summary>
public class AirlineEntity : BaseEntity
{
    /// <summary>
    /// IATA airline designator in upper case, e.g. "TK", "OS", "W6" (two letters or digits).
    /// It is also the prefix of the airline's flight numbers ("TK1022").
    /// </summary>
    public string IataCode { get; set; } = string.Empty;

    /// <summary>
    /// Display name, e.g. "Turkish Airlines".
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Highest compensation the airline pays for one lost baggage claim, in the base currency (KM).
    /// Used later by compensation claims.
    /// </summary>
    public decimal MaxCompensationAmount { get; set; }

    /// <summary>
    /// How many days the airline searches for delayed baggage before it is declared lost (usually 21).
    /// </summary>
    public int SearchPeriodDays { get; set; }

    /// <summary>
    /// Flights of this airline (read-only navigation, flights are added through <see cref="FlightEntity"/>).
    /// </summary>
    public IReadOnlyCollection<FlightEntity> Flights { get; private set; } = new List<FlightEntity>();

    /// <summary>
    /// Single source of truth for technical/business constraints.
    /// Used in validators and EF configuration.
    /// </summary>
    public static class Constraints
    {
        public const int IataCodeLength = 2;

        public const int NameMaxLength = 100;

        /// <summary>Two upper-case letters or digits, e.g. "TK", "W6" (checked after trimming and upper-casing).</summary>
        public const string IataCodePattern = "^[A-Z0-9]{2}$";

        /// <summary>
        /// Upper limit for the compensation, only to catch typing errors (an extra zero).
        /// Real limits are around 3,000 KM (Montreal Convention: 1,288 SDR per passenger).
        /// </summary>
        public const decimal MaxCompensationAmountLimit = 100_000m;

        public const int SearchPeriodDaysMin = 1;

        /// <summary>Airlines search for delayed baggage for 21 days; more than 90 makes no sense.</summary>
        public const int SearchPeriodDaysMax = 90;
    }

    /// <summary>"tk " → "TK"</summary>
    public static string NormalizeIataCode(string? value) => (value ?? string.Empty).Trim().ToUpperInvariant();
}
