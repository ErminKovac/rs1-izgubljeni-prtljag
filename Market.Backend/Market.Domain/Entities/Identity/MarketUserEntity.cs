// MarketUserEntity.cs
using Market.Domain.Common;
using Market.Domain.Entities.Locations;


namespace Market.Domain.Entities.Identity;

public sealed class MarketUserEntity : BaseEntity
{
    public string Firstname { get; set; } = string.Empty;
    public string Lastname { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Street and house number, e.g. "Maršala Tita 1". (optional)
    /// </summary>
    public string? Address { get; set; }

    /// <summary>
    /// City, e.g. "Sarajevo". (optional)
    /// </summary>
    public string? City { get; set; }

    // Roles (issue #5). A user without any role is a passenger (registered user).
    // The same user can be an administrator and an airport employee, but not an employee and a courier.

    /// <summary>Administrator: manages reference data, flights and user roles.</summary>
    public bool IsAdmin { get; set; }

    /// <summary>Role from the starter project; not used by the lost baggage system.</summary>
    public bool IsManager { get; set; }

    /// <summary>Airport employee: records found baggage, confirms matches, assigns deliveries. Works at <see cref="AirportId"/>.</summary>
    public bool IsEmployee { get; set; }

    /// <summary>Courier: delivers found baggage to the passenger (#13).</summary>
    public bool IsCourier { get; set; }

    /// <summary>The airport where the employee works; required when <see cref="IsEmployee"/> is true, otherwise null.</summary>
    public int? AirportId { get; set; }

    public AirportEntity? Airport { get; set; }

    public int TokenVersion { get; set; } = 0;// For global revocation
    public bool IsEnabled { get; set; } = true; // New accounts are enabled unless explicitly disabled
    public ICollection<RefreshTokenEntity> RefreshTokens { get; private set; } = new List<RefreshTokenEntity>();


    /// <summary>
    /// Single source of truth for technical/business constraints.
    /// Used in validators and EF configuration.
    /// </summary>
    public static class Constraints
    {
        public const int FirstnameMaxLength = 100;

        public const int LastnameMaxLength = 100;

        public const int EmailMaxLength = 200;

        public const int AddressMaxLength = 200;

        public const int CityMaxLength = 100;
    }
}
