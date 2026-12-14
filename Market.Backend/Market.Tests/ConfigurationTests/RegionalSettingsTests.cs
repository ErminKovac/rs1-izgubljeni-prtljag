using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Market.API.Localization;
using Microsoft.Extensions.Configuration;

namespace Market.Tests.ConfigurationTests;

/// <summary>
/// Regional settings on the backend (#30): the culture comes from configuration and formats like the frontend.
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class RegionalSettingsTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public RegionalSettingsTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static IConfiguration Config(string? culture) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["Localization:Culture"] = culture })
        .Build();

    [Theory]
    [InlineData("bs-Latn-BA", "1.234,50")]
    [InlineData(null, "1.234,50")]       // missing setting → bs-Latn-BA
    [InlineData("en-US", "1,234.50")]    // another culture is only a change in appsettings.json
    public void ConfigureAppCulture_FormatsNumbersByConfiguredCulture(string? configured, string expected)
    {
        var before = (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture);
        try
        {
            var culture = Config(configured).ConfigureAppCulture();

            Assert.Equal(expected, 1234.5m.ToString("N2", culture));
        }
        finally
        {
            // the default is global for the process: put it back for the other tests
            CultureInfo.DefaultThreadCurrentCulture = before.Item1;
            CultureInfo.DefaultThreadCurrentUICulture = before.Item2;
        }
    }

    [Fact]
    public void BosnianCulture_DateAndDecimalSeparators()
    {
        var bs = CultureInfo.GetCultureInfo(AppLocalization.DefaultCulture);

        Assert.Equal(",", bs.NumberFormat.NumberDecimalSeparator);
        Assert.Equal("14.12.2026. 09:05", new DateTime(2026, 12, 14, 9, 5, 0).ToString("dd.MM.yyyy. HH:mm", bs));
    }

    [Fact]
    public async Task ValidationMessage_UsesRegionalNumberFormat()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        var response = await client.PostAsJsonAsync("/Airlines",
            new { IataCode = "ZY", Name = "Test", MaxCompensationAmount = 250000m, SearchPeriodDays = 21 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        // 100000 → "100.000" (bs-BA thousands separator), not "100000" or "100,000"
        Assert.Contains("100.000 KM", await response.Content.ReadAsStringAsync());
    }
}
