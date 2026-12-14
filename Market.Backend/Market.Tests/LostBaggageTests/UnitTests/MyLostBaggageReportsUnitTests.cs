using Market.Application.Abstractions;
using Market.Application.Common;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.ListMine;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.LostBaggageTests.UnitTests;

/// <summary>
/// "My reports" (issue #7): a passenger sees only their own reports, on an empty InMemory database.
/// </summary>
public class MyLostBaggageReportsUnitTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private sealed class FakeCurrentUser(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => "passenger@test.local";
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
        public bool IsManager => false;
        public bool IsEmployee => false;
        public bool IsCourier => false;
        public int? AirportId => null;
    }

    private sealed record Data(DatabaseContext Context, MarketUserEntity Azra, MarketUserEntity Nina,
        LostBaggageReportEntity AzraOld, LostBaggageReportEntity AzraNew, LostBaggageReportEntity NinaReport);

    private static async Task<Data> CreateDataAsync()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider(Now));

        var city = new CityEntity { Name = "Sarajevo", Country = new CountryEntity { Name = "BiH", IsoCode = "BA" } };
        var sjj = new AirportEntity { Name = "Sarajevo", IataCode = "SJJ", City = city };
        var ist = new AirportEntity { Name = "Istanbul", IataCode = "IST", City = city };
        var tk = new AirlineEntity { IataCode = "TK", Name = "Turkish Airlines" };
        var azra = new MarketUserEntity { Firstname = "Azra", Lastname = "Smajić", Email = "azra@test.local" };
        var nina = new MarketUserEntity { Firstname = "Nina", Lastname = "Bijedić", Email = "nina@test.local" };
        var flight = new FlightEntity
        {
            FlightNumber = "TK1021", Airline = tk, DepartureAirport = ist, ArrivalAirport = sjj,
            DepartureTimeUtc = Now.AddDays(-2), ArrivalTimeUtc = Now.AddDays(-2).AddHours(2)
        };

        // users first, so they have ids for the first history row
        context.AddRange(azra, nina, flight);
        await context.SaveChangesAsync();

        var azraOld = Report(azra, flight, "TK483920", "Crveni kofer", LostBaggageStatus.Searching, Now.AddDays(-2));
        var azraNew = Report(azra, flight, null, "Plava torba s opremom za ronjenje", LostBaggageStatus.Reported, Now.AddHours(-1));
        var ninaReport = Report(nina, flight, "TK551207", "Crni ranac", LostBaggageStatus.Reported, Now.AddHours(-2));

        context.AddRange(azraOld, azraNew, ninaReport);
        await context.SaveChangesAsync();
        return new Data(context, azra, nina, azraOld, azraNew, ninaReport);
    }

    private static LostBaggageReportEntity Report(MarketUserEntity passenger, FlightEntity flight, string? tag,
        string description, LostBaggageStatus status, DateTime reportedAt)
    {
        var report = new LostBaggageReportEntity
        {
            Passenger = passenger,
            Flight = flight,
            TagNumber = tag,
            BaggageType = BaggageType.Suitcase,
            Color = "crvena",
            Description = description
        };
        // the status has a private setter (#11): it changes only through the entity's methods
        report.MarkReported(passenger.Id, reportedAt);
        if (status != LostBaggageStatus.Reported)
            report.ChangeStatus(status, changedById: null, reportedAt.AddHours(1));
        return report;
    }

    private static Task<PageResult<ListMyLostBaggageReportsQueryDto>> ListAsync(Data d, MarketUserEntity user,
        ListMyLostBaggageReportsQuery query) =>
        new ListMyLostBaggageReportsQueryHandler(d.Context, new FakeCurrentUser(user.Id)).Handle(query, CancellationToken.None);

    [Fact]
    public async Task List_ShowsOnlyOwnReports_NewestFirst()
    {
        var d = await CreateDataAsync();

        var page = await ListAsync(d, d.Azra, new ListMyLostBaggageReportsQuery());

        Assert.Equal(2, page.TotalItems);
        Assert.Equal([d.AzraNew.Id, d.AzraOld.Id], page.Items.Select(x => x.Id));
        Assert.Equal($"LB{d.AzraNew.Id:D6}", page.Items[0].ReferenceNumber);
        Assert.Equal("TK1021", page.Items[0].FlightNumber);
        Assert.Equal("IST", page.Items[0].DepartureAirportIataCode);
    }

    [Fact]
    public async Task List_FilterByStatus()
    {
        var d = await CreateDataAsync();

        var page = await ListAsync(d, d.Azra, new ListMyLostBaggageReportsQuery { Status = LostBaggageStatus.Searching });

        Assert.Equal(d.AzraOld.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task List_SearchByReferenceTagOrDescription()
    {
        var d = await CreateDataAsync();

        var byReference = await ListAsync(d, d.Azra, new ListMyLostBaggageReportsQuery { Search = $"lb{d.AzraOld.Id:D6}" });
        var byTag = await ListAsync(d, d.Azra, new ListMyLostBaggageReportsQuery { Search = "tk 483" });
        var byDescription = await ListAsync(d, d.Azra, new ListMyLostBaggageReportsQuery { Search = "RONJENJE" });

        Assert.Equal(d.AzraOld.Id, Assert.Single(byReference.Items).Id);
        Assert.Equal(d.AzraOld.Id, Assert.Single(byTag.Items).Id);
        Assert.Equal(d.AzraNew.Id, Assert.Single(byDescription.Items).Id);
    }

    [Fact]
    public async Task List_SearchingSomeoneElsesReference_FindsNothing()
    {
        var d = await CreateDataAsync();

        var page = await ListAsync(d, d.Azra, new ListMyLostBaggageReportsQuery { Search = $"LB{d.NinaReport.Id:D6}" });

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Details_OwnReport_ReturnsFlightAndDescription()
    {
        var d = await CreateDataAsync();

        var dto = await new GetMyLostBaggageReportByIdQueryHandler(d.Context, new FakeCurrentUser(d.Azra.Id))
            .Handle(new GetMyLostBaggageReportByIdQuery { Id = d.AzraOld.Id }, CancellationToken.None);

        Assert.Equal("Crveni kofer", dto.Description);
        Assert.Equal("Turkish Airlines", dto.AirlineName);
        Assert.Equal("Sarajevo", dto.ArrivalAirportName);
        Assert.Equal(LostBaggageStatus.Searching, dto.Status);
    }

    [Fact]
    public async Task Details_SomeoneElsesReport_ThrowsNotFound()
    {
        var d = await CreateDataAsync();

        // Nina's report exists, but for Azra it looks exactly like a missing one
        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new GetMyLostBaggageReportByIdQueryHandler(d.Context, new FakeCurrentUser(d.Azra.Id))
                .Handle(new GetMyLostBaggageReportByIdQuery { Id = d.NinaReport.Id }, CancellationToken.None));
    }

    [Theory]
    [InlineData("LB000042", 42)]
    [InlineData(" lb42 ", 42)]
    [InlineData("LB", null)]
    [InlineData("LB0", null)]
    [InlineData("LB-12", null)]
    [InlineData("TK483920", null)]
    [InlineData(null, null)]
    public void TryParseReferenceNumber(string? text, int? expected)
    {
        Assert.Equal(expected, LostBaggageReportEntity.TryParseReferenceNumber(text));
    }
}
