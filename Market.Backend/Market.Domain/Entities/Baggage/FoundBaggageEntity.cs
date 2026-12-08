using Market.Domain.Common;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;

namespace Market.Domain.Entities.Baggage;

/// <summary>
/// A piece of baggage that an airport employee found and recorded, e.g. a red suitcase found
/// at Sarajevo airport after flight TK1021. Later (#9) it is compared with passengers' lost baggage reports.
/// </summary>
public class FoundBaggageEntity : BaseEntity
{
    /// <summary>
    /// Airport where the baggage was found.
    /// </summary>
    public int AirportId { get; set; }

    public AirportEntity? Airport { get; set; }

    /// <summary>
    /// Flight the baggage came with, if known (e.g. from the tag). (optional)
    /// </summary>
    public int? FlightId { get; set; }

    public FlightEntity? Flight { get; set; }

    /// <summary>
    /// Employee who recorded the baggage (set from the logged-in user, never from the request).
    /// </summary>
    public int RecordedById { get; set; }

    public MarketUserEntity? RecordedBy { get; set; }

    /// <summary>
    /// Number from the baggage tag, upper case without spaces, e.g. "TK123456" or "0235123456". (optional)
    /// </summary>
    public string? TagNumber { get; set; }

    public BaggageType BaggageType { get; set; }

    /// <summary>
    /// Main colour as the employee sees it, e.g. "crvena", "tamnoplava".
    /// </summary>
    public string Color { get; set; } = string.Empty;

    /// <summary>
    /// What the baggage looks like (brand, size, damage, stickers...), used to match it with reports.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// When the baggage was found (UTC). Cannot be in the future.
    /// </summary>
    public DateTime FoundAtUtc { get; set; }

    /// <summary>
    /// Brings a tag number to the stored form: no spaces, upper case ("tk 123 456" → "TK123456").
    /// Empty input becomes null (the tag is optional).
    /// </summary>
    public static string? NormalizeTagNumber(string? tagNumber)
    {
        var value = string.Concat((tagNumber ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        return value.Length == 0 ? null : value;
    }

    /// <summary>
    /// Single source of truth for technical/business constraints.
    /// Used in validators and EF configuration.
    /// </summary>
    public static class Constraints
    {
        public const int TagNumberMinLength = 6;

        public const int TagNumberMaxLength = 10;

        /// <summary>
        /// 6-10 letters or digits: the 10-digit IATA licence plate ("0235123456") or the short
        /// form with the airline code ("TK123456"). Checked after normalization.
        /// </summary>
        public const string TagNumberPattern = "^[A-Z0-9]{6,10}$";

        public const int ColorMaxLength = 30;

        public const int DescriptionMaxLength = 1000;
    }
}
