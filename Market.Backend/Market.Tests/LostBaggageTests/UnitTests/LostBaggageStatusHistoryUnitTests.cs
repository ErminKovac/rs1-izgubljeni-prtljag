using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.Baggage.LostBaggageReports.Commands.ChangeStatus;
using Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.LostBaggageTests.UnitTests;

/// <summary>
/// Status history of a lost baggage report (issue #11): allowed transitions, one history row per change,
/// who changed it, and how the passenger sees it.
/// </summary>
public class LostBaggageStatusHistoryUnitTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private sealed class FakeCurrentUser(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => "user@test.local";
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
        public bool IsManager => false;
        public bool IsEmployee => true;
        public bool IsCourier => false;
        public int? AirportId => null;
    }

    // --- entity (no database) ---

    private static LostBaggageReportEntity NewReport()
    {
        var report = new LostBaggageReportEntity { PassengerId = 7, FlightId = 1, Color = "crvena", Description = "Kofer" };
        report.MarkReported(passengerId: 7, Now);
        return report;
    }

    [Theory]
    [InlineData(LostBaggageStatus.Reported, LostBaggageStatus.Searching, true)]
    [InlineData(LostBaggageStatus.Reported, LostBaggageStatus.Delivered, false)]   // skips search and delivery
    [InlineData(LostBaggageStatus.Reported, LostBaggageStatus.Reported, false)]    // no change is not a change
    [InlineData(LostBaggageStatus.Searching, LostBaggageStatus.DeclaredLost, true)]
    [InlineData(LostBaggageStatus.Matched, LostBaggageStatus.Searching, true)]     // passenger: "not my bag" (#12)
    [InlineData(LostBaggageStatus.OutForDelivery, LostBaggageStatus.Searching, false)]
    public void CanChangeTo_FollowsTheAllowedPaths(LostBaggageStatus from, LostBaggageStatus to, bool expected)
    {
        var report = NewReport();
        // walk the normal path up to "from"
        var path = new[] { LostBaggageStatus.Searching, LostBaggageStatus.Matched, LostBaggageStatus.OutForDelivery };
        foreach (var step in path.TakeWhile(_ => report.Status != from))
            report.ChangeStatus(step, null, Now);
        Assert.Equal(from, report.Status);

        Assert.Equal(expected, report.CanChangeTo(to));
    }

    [Fact]
    public void FinalStatuses_HaveNoNextStatus()
    {
        var report = NewReport();
        report.ChangeStatus(LostBaggageStatus.Searching, null, Now);
        report.ChangeStatus(LostBaggageStatus.DeclaredLost, null, Now);
        report.ChangeStatus(LostBaggageStatus.Compensated, null, Now);

        Assert.Empty(report.NextStatuses);
    }

    [Fact]
    public void MarkReported_WritesFirstRow_WithoutOldStatus()
    {
        var report = NewReport();

        var row = Assert.Single(report.StatusHistory);
        Assert.Null(row.OldStatus);
        Assert.Equal(LostBaggageStatus.Reported, row.NewStatus);
        Assert.Equal(7, row.ChangedById);
        Assert.Equal(Now, row.ChangedAtUtc);
    }

    [Fact]
    public void ChangeStatus_AddsRowWithOldAndNewStatus_WhoAndNote()
    {
        var report = NewReport();

        report.ChangeStatus(LostBaggageStatus.Searching, changedById: 3, Now.AddHours(2), "  Provjera trake 3  ");

        Assert.Equal(LostBaggageStatus.Searching, report.Status);
        Assert.Equal(2, report.StatusHistory.Count);
        var row = report.StatusHistory[1];
        Assert.Equal(LostBaggageStatus.Reported, row.OldStatus);
        Assert.Equal(LostBaggageStatus.Searching, row.NewStatus);
        Assert.Equal(3, row.ChangedById);
        Assert.Equal(Now.AddHours(2), row.ChangedAtUtc);
        Assert.Equal("Provjera trake 3", row.Note);
    }

    [Fact]
    public void ChangeStatus_NotAllowed_Throws_AndNothingChanges()
    {
        var report = NewReport();

        Assert.Throws<InvalidOperationException>(() => report.ChangeStatus(LostBaggageStatus.Delivered, 3, Now));

        Assert.Equal(LostBaggageStatus.Reported, report.Status);
        Assert.Single(report.StatusHistory);
    }

    // --- handlers (InMemory database) ---

    private sealed record Data(DatabaseContext Context, MarketUserEntity Azra, MarketUserEntity Employee, FlightEntity Flight);

    private static async Task<Data> CreateDataAsync()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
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
        return new Data(context, azra, employee, flight);
    }

    private static async Task<int> CreateReportAsync(Data d)
    {
        var result = await new CreateLostBaggageReportCommandHandler(d.Context, new FakeCurrentUser(d.Azra.Id), new FakeTimeProvider(Now))
            .Handle(new CreateLostBaggageReportCommand
            {
                FlightId = d.Flight.Id, BaggageType = BaggageType.Suitcase, Color = "crvena", Description = "Crveni kofer"
            }, CancellationToken.None);
        return result.Id;
    }

    private static Task ChangeAsync(Data d, int reportId, LostBaggageStatus status, string? note = null) =>
        new ChangeLostBaggageStatusCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id), new FakeTimeProvider(Now.AddHours(1)))
            .Handle(new ChangeLostBaggageStatusCommand { Id = reportId, NewStatus = status, Note = note }, CancellationToken.None);

    [Fact]
    public async Task CreateReport_SavesFirstHistoryRow()
    {
        var d = await CreateDataAsync();

        var id = await CreateReportAsync(d);

        var row = await d.Context.LostBaggageStatusHistory.SingleAsync(h => h.ReportId == id);
        Assert.Null(row.OldStatus);
        Assert.Equal(LostBaggageStatus.Reported, row.NewStatus);
        Assert.Equal(d.Azra.Id, row.ChangedById);
    }

    [Fact]
    public async Task ChangeStatusHandler_SavesStatusAndHistory_ByLoggedInEmployee()
    {
        var d = await CreateDataAsync();
        var id = await CreateReportAsync(d);

        await ChangeAsync(d, id, LostBaggageStatus.Searching, "Provjera trake 3");

        var report = await d.Context.LostBaggageReports.Include(r => r.StatusHistory).SingleAsync(r => r.Id == id);
        Assert.Equal(LostBaggageStatus.Searching, report.Status);
        var last = report.StatusHistory.OrderBy(h => h.ChangedAtUtc).Last();
        Assert.Equal(d.Employee.Id, last.ChangedById);
        Assert.Equal(Now.AddHours(1), last.ChangedAtUtc);
    }

    [Fact]
    public async Task ChangeStatusHandler_NotAllowed_ThrowsBusinessRule()
    {
        var d = await CreateDataAsync();
        var id = await CreateReportAsync(d);

        var ex = await Assert.ThrowsAsync<MarketBusinessRuleException>(() => ChangeAsync(d, id, LostBaggageStatus.Delivered));
        Assert.Equal("lostBaggage.invalidStatusTransition", ex.Code);
    }

    [Fact]
    public async Task ChangeStatusHandler_UnknownReport_ThrowsNotFound()
    {
        var d = await CreateDataAsync();

        await Assert.ThrowsAsync<MarketNotFoundException>(() => ChangeAsync(d, 999, LostBaggageStatus.Searching));
    }

    [Fact]
    public async Task Details_ShowHistoryOldestFirst_WithoutStaffNames()
    {
        var d = await CreateDataAsync();
        var id = await CreateReportAsync(d);
        await ChangeAsync(d, id, LostBaggageStatus.Searching, "Provjera trake 3");

        var dto = await new GetMyLostBaggageReportByIdQueryHandler(d.Context, new FakeCurrentUser(d.Azra.Id))
            .Handle(new GetMyLostBaggageReportByIdQuery { Id = id }, CancellationToken.None);

        Assert.Collection(dto.StatusHistory,
            first =>
            {
                Assert.Null(first.OldStatus);
                Assert.Equal(StatusChangedBy.Passenger, first.ChangedBy);
            },
            second =>
            {
                Assert.Equal(LostBaggageStatus.Searching, second.NewStatus);
                Assert.Equal(StatusChangedBy.Staff, second.ChangedBy);
                Assert.Equal("Provjera trake 3", second.Note);
            });
    }
}
