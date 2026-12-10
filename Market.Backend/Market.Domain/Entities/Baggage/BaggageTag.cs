namespace Market.Domain.Entities.Baggage;

/// <summary>
/// The number from a baggage tag, shared by found baggage (#8) and lost baggage reports (#6).
/// Both sides must store it the same way, otherwise matching by tag (#9) would miss
/// "TK 123 456" vs "tk123456".
/// </summary>
public static class BaggageTag
{
    public const int MinLength = 6;

    public const int MaxLength = 10;

    /// <summary>
    /// 6-10 letters or digits: the 10-digit IATA licence plate ("0235123456") or the short
    /// form with the airline code ("TK123456"). Checked after normalization.
    /// </summary>
    public const string Pattern = "^[A-Z0-9]{6,10}$";

    /// <summary>
    /// Brings a tag number to the stored form: no spaces, upper case ("tk 123 456" → "TK123456").
    /// Empty input becomes null (the tag is optional).
    /// </summary>
    public static string? Normalize(string? tagNumber)
    {
        var value = string.Concat((tagNumber ?? string.Empty).Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant();
        return value.Length == 0 ? null : value;
    }
}
