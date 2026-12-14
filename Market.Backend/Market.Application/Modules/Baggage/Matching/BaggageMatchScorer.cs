using System.Globalization;
using System.Text;

namespace Market.Application.Modules.Baggage.Matching;

/// <summary>
/// What the scorer needs to know about one bag (reported or found). AirportId is where the bag should be /
/// was found: for a report the airport where its flight landed.
/// </summary>
public sealed record MatchBaggage(
    string? TagNumber,
    int? FlightId,
    int AirportId,
    BaggageType BaggageType,
    string Color,
    string Description);

public sealed record MatchScore(int Score, IReadOnlyList<MatchReason> Reasons);

/// <summary>
/// Score 0-100: how likely a found item is the reported baggage (#9). Pure C# without a database,
/// so every rule is easy to unit test. Points (the sum is at most 100):
///   same tag 45 · same flight 20 (or only the same airport 10) · same type 10 · similar colour 10 ·
///   similar description up to 15.
/// The weights are constants, so the rule is visible in one place and easy to change.
/// </summary>
public static class BaggageMatchScorer
{
    public const int SameTagPoints = 45;
    public const int SameFlightPoints = 20;
    public const int SameAirportPoints = 10;
    public const int SameTypePoints = 10;
    public const int SimilarColorPoints = 10;
    public const int DescriptionMaxPoints = 15;

    /// <summary>Below this score a pair is not shown as a suggestion (it would only be noise).</summary>
    public const int DefaultMinScore = 30;

    /// <summary>Words shorter than this ("s", "i", "na", "oko") say nothing about the bag.</summary>
    private const int MinWordLength = 4;

    /// <summary>Words are compared by their first 5 letters, so "kofer" = "kofera", "točkića" = "točkići".</summary>
    private const int WordStemLength = 5;

    public static MatchScore Score(MatchBaggage reported, MatchBaggage found)
    {
        var score = 0;
        var reasons = new List<MatchReason>();

        // tags are stored normalized (BaggageTag.Normalize), so == is enough
        if (reported.TagNumber is not null && reported.TagNumber == found.TagNumber)
        {
            score += SameTagPoints;
            reasons.Add(MatchReason.SameTag);
        }

        if (found.FlightId is not null && found.FlightId == reported.FlightId)
        {
            score += SameFlightPoints;
            reasons.Add(MatchReason.SameFlight);
        }
        else if (found.AirportId == reported.AirportId)
        {
            score += SameAirportPoints;
            reasons.Add(MatchReason.SameAirport);
        }

        if (found.BaggageType == reported.BaggageType)
        {
            score += SameTypePoints;
            reasons.Add(MatchReason.SameType);
        }

        if (IsSimilarColor(reported.Color, found.Color))
        {
            score += SimilarColorPoints;
            reasons.Add(MatchReason.SimilarColor);
        }

        var descriptionPoints = (int)Math.Round(DescriptionSimilarity(reported.Description, found.Description) * DescriptionMaxPoints);
        if (descriptionPoints > 0)
        {
            score += descriptionPoints;
            reasons.Add(MatchReason.SimilarDescription);
        }

        return new MatchScore(Math.Min(score, 100), reasons);
    }

    /// <summary>"plava" and "Tamnoplava" are similar; "crna" and "crvena" are not.</summary>
    public static bool IsSimilarColor(string a, string b)
    {
        var x = Simplify(a);
        var y = Simplify(b);
        return x.Length > 0 && y.Length > 0 && (x.Contains(y) || y.Contains(x));
    }

    /// <summary>
    /// Share of common words (Jaccard index): common / all different words of both descriptions, 0 to 1.
    /// "Crveni tvrdi kofer, četiri točkića" vs "Tvrdi kofer, četiri točkića, naljepnica" → 4 common of 6 → 0.67.
    /// </summary>
    public static double DescriptionSimilarity(string a, string b)
    {
        var x = Words(a);
        var y = Words(b);
        if (x.Count == 0 || y.Count == 0)
            return 0;

        var common = x.Intersect(y).Count();
        var all = x.Union(y).Count();
        return (double)common / all;
    }

    private static HashSet<string> Words(string text) =>
        Simplify(text)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= MinWordLength)
            .Select(w => w.Length > WordStemLength ? w[..WordStemLength] : w)
            .ToHashSet();

    /// <summary>Lower case, without diacritics (č → c, đ → d) and without punctuation.</summary>
    private static string Simplify(string text)
    {
        var decomposed = (text ?? string.Empty).ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue; // the hook of č, the accent of ć
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }
        return sb.ToString().Trim();
    }
}
