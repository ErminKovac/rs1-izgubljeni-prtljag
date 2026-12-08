using Market.Domain.Common;

namespace Market.Domain.Entities.Flights;

/// <summary>
/// Represents an airline, e.g. "Turkish Airlines" (TK).
/// The full reference data (admin CRUD) is issue #3; issue #4 adds the table, seed data and a read-only list,
/// because every flight belongs to an airline.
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
    }
}
