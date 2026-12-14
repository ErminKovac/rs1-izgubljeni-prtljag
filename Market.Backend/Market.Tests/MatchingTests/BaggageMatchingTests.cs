using System.Net;
using System.Net.Http.Json;
using Market.Application.Common;
using Market.Application.Modules.Baggage.Matching;
using Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.MatchingTests;

/// <summary>
/// Score of a found item against a lost report (issue #9): unit tests of the scorer (no database).
/// </summary>
public class BaggageMatchScorerTests
{
    private static MatchBaggage Bag(string? tag = null, int? flight = 1, int airport = 1,
        BaggageType type = BaggageType.Suitcase, string color = "crvena", string description = "Crveni tvrdi kofer") =>
        new(tag, flight, airport, type, color, description);

    [Fact]
    public void EverythingTheSame_ScoreIs100_WithAllReasons()
    {
        var bag = Bag(tag: "TK483920");

        var result = BaggageMatchScorer.Score(bag, bag);

        Assert.Equal(100, result.Score);
        Assert.Equal(
            [MatchReason.SameTag, MatchReason.SameFlight, MatchReason.SameType, MatchReason.SimilarColor, MatchReason.SimilarDescription],
            result.Reasons);
    }

    [Fact]
    public void NothingInCommon_ScoreIs0()
    {
        var result = BaggageMatchScorer.Score(
            Bag(tag: "TK483920"),
            Bag(tag: "PC771204", flight: 2, airport: 2, type: BaggageType.Stroller, color: "zelena", description: "Sklopiva kolica"));

        Assert.Equal(0, result.Score);
        Assert.Empty(result.Reasons);
    }

    [Fact]
    public void FoundWithoutFlight_AtTheLandingAirport_GetsAirportPointsInsteadOfFlight()
    {
        var result = BaggageMatchScorer.Score(Bag(), Bag(flight: null, color: "zelena", description: "x"));

        Assert.Contains(MatchReason.SameAirport, result.Reasons);
        Assert.DoesNotContain(MatchReason.SameFlight, result.Reasons);
        Assert.Equal(BaggageMatchScorer.SameAirportPoints + BaggageMatchScorer.SameTypePoints, result.Score);
    }

    [Fact]
    public void ReportWithoutTag_DoesNotMatchFoundWithoutTag_ByTag()
    {
        // null == null must not count as "the same tag"
        var result = BaggageMatchScorer.Score(Bag(tag: null), Bag(tag: null));

        Assert.DoesNotContain(MatchReason.SameTag, result.Reasons);
    }

    [Theory]
    [InlineData("plava", "Tamnoplava", true)]
    [InlineData("crna", "crvena", false)]
    [InlineData("smeđa", "smeda", true)]   // diacritics do not matter
    [InlineData("", "crna", false)]
    public void IsSimilarColor(string a, string b, bool expected)
    {
        Assert.Equal(expected, BaggageMatchScorer.IsSimilarColor(a, b));
    }

    [Fact]
    public void DescriptionSimilarity_CommonWordsWithDifferentEndingsAndDiacritics()
    {
        // kofer/kofera, točkića/tockici, četiri/cetiri are the same words; "s" and "i" are ignored
        var similarity = BaggageMatchScorer.DescriptionSimilarity(
            "Crveni kofer s četiri točkića",
            "kofera, cetiri tockici i ručka");

        // common: kofer, cetir, tocki (3); all: crven, kofer, cetir, tocki, rucka (5)
        Assert.Equal(3.0 / 5, similarity, 3);
    }
}

/// <summary>
/// The suggestions query on an InMemory database (issue #9).
/// </summary>
public class MatchSuggestionsHandlerTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private sealed record Data(DatabaseContext Context, LostBaggageReportEntity Report, FoundBaggageEntity Same,
        FoundBaggageEntity Similar, FoundBaggageEntity BeforeTakeOff, FoundBaggageEntity OtherAirport);

    private static async Task<Data> CreateDataAsync(LostBaggageStatus reportStatus = LostBaggageStatus.Reported)
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new DatabaseContext(options, new FakeTimeProvider(Now));

        var city = new CityEntity { Name = "Sarajevo", Country = new CountryEntity { Name = "BiH", IsoCode = "BA" } };
        var sjj = new AirportEntity { Name = "Sarajevo", IataCode = "SJJ", City = city };
        var ist = new AirportEntity { Name = "Istanbul", IataCode = "IST", City = city };
        var flight = new FlightEntity
        {
            FlightNumber = "TK1021", Airline = new AirlineEntity { IataCode = "TK", Name = "Turkish Airlines" },
            DepartureAirport = ist, ArrivalAirport = sjj,
            DepartureTimeUtc = Now.AddHours(-6), ArrivalTimeUtc = Now.AddHours(-4)
        };
        var azra = new MarketUserEntity { Firstname = "Azra", Lastname = "Smajić", Email = "azra@test.local" };
        var employee = new MarketUserEntity { Firstname = "Amra", Lastname = "Službenik", Email = "e@test.local", IsEmployee = true };
        context.AddRange(azra, employee, flight);
        await context.SaveChangesAsync();

        var report = new LostBaggageReportEntity
        {
            PassengerId = azra.Id, FlightId = flight.Id, TagNumber = "TK483920", BaggageType = BaggageType.Suitcase,
            Color = "crvena", Description = "Crveni tvrdi kofer, četiri točkića"
        };
        report.MarkReported(azra.Id, Now.AddHours(-3));
        if (reportStatus != LostBaggageStatus.Reported)
        {
            report.ChangeStatus(LostBaggageStatus.Searching, null, Now);
            if (reportStatus != LostBaggageStatus.Searching)
                report.ChangeStatus(reportStatus, null, Now);
        }

        FoundBaggageEntity Found(int? flightId, AirportEntity airport, string? tag, string color, string description, DateTime foundAt) => new()
        {
            Airport = airport, FlightId = flightId, TagNumber = tag, BaggageType = BaggageType.Suitcase, Color = color,
            Description = description, FoundAtUtc = foundAt, RecordedById = employee.Id
        };

        var same = Found(flight.Id, sjj, "TK483920", "crvena", "Tvrdi kofer, četiri točkića", Now.AddHours(-2));
        var similar = Found(null, sjj, null, "tamnocrvena", "Kofer bez oznake", Now.AddHours(-1));
        var beforeTakeOff = Found(flight.Id, sjj, "TK483920", "crvena", "Tvrdi kofer", Now.AddHours(-7));
        var otherAirport = Found(null, ist, null, "crvena", "Crveni kofer", Now.AddHours(-1));

        context.AddRange(report, same, similar, beforeTakeOff, otherAirport);
        await context.SaveChangesAsync();
        return new Data(context, report, same, similar, beforeTakeOff, otherAirport);
    }

    private static Task<PageResult<ListMatchSuggestionsQueryDto>> ListAsync(Data d, ListMatchSuggestionsQuery query) =>
        new ListMatchSuggestionsQueryHandler(d.Context).Handle(query, CancellationToken.None);

    [Fact]
    public async Task Suggestions_BestFirst_WithoutItemsFoundBeforeTakeOffOrElsewhere()
    {
        var d = await CreateDataAsync();

        var page = await ListAsync(d, new ListMatchSuggestionsQuery());

        Assert.Equal([d.Same.Id, d.Similar.Id], page.Items.Select(x => x.Found.Id));
        Assert.True(page.Items[0].Score > page.Items[1].Score);
        Assert.Contains(MatchReason.SameTag, page.Items[0].Reasons);
        Assert.Equal($"LB{d.Report.Id:D6}", page.Items[0].Report.ReferenceNumber);
        Assert.Equal("Azra Smajić", page.Items[0].Report.PassengerName);
    }

    [Fact]
    public async Task Suggestions_MinScore_HidesWeakPairs()
    {
        var d = await CreateDataAsync();

        var page = await ListAsync(d, new ListMatchSuggestionsQuery { MinScore = 80 });

        Assert.Equal(d.Same.Id, Assert.Single(page.Items).Found.Id);
    }

    [Theory]
    [InlineData(LostBaggageStatus.Searching, 2)]   // still looked for → suggestions
    [InlineData(LostBaggageStatus.Matched, 0)]     // already matched → no more suggestions
    public async Task Suggestions_OnlyForOpenReports(LostBaggageStatus status, int expected)
    {
        var d = await CreateDataAsync(status);

        var page = await ListAsync(d, new ListMatchSuggestionsQuery());

        Assert.Equal(expected, page.TotalItems);
    }
}

/// <summary>
/// Suggestions through the API (issue #9), on the seeded demo data.
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class BaggageMatchingIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public BaggageMatchingIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Suggestions_Passenger_ShouldReturnForbidden()
    {
        var client = await _factory.GetAuthenticatedClientAsync("nina.bijedic@email.com", "Customer123!");

        var response = await client.GetAsync("/BaggageMatches/suggestions");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Suggestions_Employee_SeesSeededRedSuitcaseWithSameTag()
    {
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail, CustomWebApplicationFactory<Program>.EmployeePassword);

        var page = await client.GetFromJsonAsync<PageResult<ListMatchSuggestionsQueryDto>>(
            "/BaggageMatches/suggestions?minScore=80&paging.pageSize=50");

        var redSuitcase = Assert.Single(page!.Items, s => s.Report.TagNumber == "TK483920" && s.Found.TagNumber == "TK483920");
        Assert.Contains(MatchReason.SameTag, redSuitcase.Reasons);
        Assert.Contains(MatchReason.SameFlight, redSuitcase.Reasons);
    }
}
