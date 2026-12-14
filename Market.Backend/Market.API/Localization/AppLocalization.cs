using System.Globalization;
using Microsoft.AspNetCore.Localization;

namespace Market.API.Localization;

/// <summary>
/// Regional settings of the backend (#30): numbers, dates and times are formatted the same way as on the
/// frontend (bs-BA: 1.234,56 and 14.12.2026.). The culture is read from appsettings.json ("Localization:Culture"),
/// so it can be changed without changing code.
///
/// Where it matters: messages for the user, e.g. $"... najviše {limit:N0} KM" → "najviše 100.000 KM".
/// Where it must NOT be used: SQL, JSON, file names, tokens → there use CultureInfo.InvariantCulture
/// (see AirlineConfiguration). JSON (System.Text.Json) and the query string model binding are always invariant.
/// </summary>
public static class AppLocalization
{
    public const string SectionName = "Localization";
    public const string DefaultCulture = "bs-Latn-BA";

    /// <summary>
    /// Culture from configuration; also set as the default for every thread
    /// (so background work without an HTTP request, e.g. the scheduler in #14, formats the same way).
    /// </summary>
    public static CultureInfo ConfigureAppCulture(this IConfiguration configuration)
    {
        var name = configuration[$"{SectionName}:Culture"];
        var culture = CultureInfo.GetCultureInfo(string.IsNullOrWhiteSpace(name) ? DefaultCulture : name);

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        return culture;
    }

    /// <summary>
    /// Every request runs in the app culture. Only one culture is supported on purpose:
    /// the browser's Accept-Language header must not switch the format to 1,234.56 for some users.
    /// </summary>
    public static IApplicationBuilder UseAppLocalization(this IApplicationBuilder app, CultureInfo culture)
    {
        return app.UseRequestLocalization(new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(culture),
            SupportedCultures = [culture],
            SupportedUICultures = [culture]
        });
    }
}
