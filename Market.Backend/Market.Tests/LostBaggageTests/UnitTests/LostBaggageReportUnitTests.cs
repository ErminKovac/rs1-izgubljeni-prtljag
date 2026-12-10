using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;
using Market.Application.Modules.Flights.Flights.Commands.Delete;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.LostBaggageTests.UnitTests;

/// <summary>
/// Rules for reporting lost baggage (issue #6), on an empty InMemory database.
/// </summary>
public class LostBaggageReportUnitTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Logged-in passenger for the handler (IAppCurrentUser without HTTP).</summary>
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

    private sealed record Data(DatabaseContext Context, MarketUserEntity Azra, MarketUserEntity Nina, FlightEntity Landed, FlightEntity Tomorrow);

    private static async Task<Data> CreateDataAsync()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new (empty) database
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider(Now));

        var city = new CityEntity { Name = "Sarajevo", Country = new CountryEntity { Name = "BiH", IsoCode = "BA" } };
        var sjj = new AirportEntity { Name = "Sarajevo", IataCode = "SJJ", City = city };
        var ist = new AirportEntity { Name = "Istanbul", IataCode = "IST", City = city };
        var tk = new AirlineEntity { IataCode = "TK", Name = "Turkish Airlines" };
        var azra = new MarketUserEntity { Firstname = "Azra", Lastname = "Smajić", Email = "azra@test.local" };
        var nina = new MarketUserEntity { Firstname = "Nina", Lastname = "Bijedić", Email = "nina@test.local" };

        var landed = new FlightEntity
        {
            FlightNumber = "TK1021", Airline = tk, DepartureAirport = ist, ArrivalAirport = sjj,
            DepartureTimeUtc = Now.AddHours(-6), ArrivalTimeUtc = Now.AddHours(-4)
        };
        var tomorrow = new FlightEntity
        {
            FlightNumber = "TK1022", Airline = tk, DepartureAirport = sjj, ArrivalAirport = ist,
            DepartureTimeUtc = Now.AddDays(1), ArrivalTimeUtc = Now.AddDays(1).AddHours(2)
        };

        context.AddRange(azra, nina, landed, tomorrow);
        await context.SaveChangesAsync();
        return new Data(context, azra, nina, landed, tomorrow);
    }

    private static CreateLostBaggageReportCommand ValidCommand(int flightId, string? tag = "tk 483 920") => new()
    {
        FlightId = flightId,
        TagNumber = tag,
        BaggageType = BaggageType.Suitcase,
        Color = " crvena ",
        Description = "Crveni tvrdi kofer s četiri točkića."
    };

    private static CreateLostBaggageReportCommandHandler Handler(Data d, MarketUserEntity passenger) =>
        new(d.Context, new FakeCurrentUser(passenger.Id), new FakeTimeProvider(Now));

    [Theory]
    [InlineData(null, true)]          // the tag is optional
    [InlineData("TK483920", true)]
    [InlineData("0235 990 011", true)] // spaces are removed
    [InlineData("TK1", false)]         // too short
    [InlineData("TK-483920", false)]   // only letters and digits
    public void Validator_TagNumberFormat(string? tag, bool isValid)
    {
        var result = new CreateLostBaggageReportCommandValidator().Validate(ValidCommand(1, tag));

        Assert.Equal(isValid, !result.Errors.Any(e => e.PropertyName == nameof(CreateLostBaggageReportCommand.TagNumber)));
    }

    [Fact]
    public void Validator_MissingFlightColorAndDescription_Fails()
    {
        var command = ValidCommand(0);
        command.Color = " ";
        command.Description = "";

        var result = new CreateLostBaggageReportCommandValidator().Validate(command);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateLostBaggageReportCommand.FlightId));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateLostBaggageReportCommand.Color));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateLostBaggageReportCommand.Description));
    }

    [Fact]
    public async Task Create_TakesPassengerFromLoggedInUser_StatusReported_AndNormalizes()
    {
        var d = await CreateDataAsync();

        var result = await Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id), CancellationToken.None);

        var report = await d.Context.LostBaggageReports.FindAsync(result.Id);
        Assert.NotNull(report);
        Assert.Equal(d.Azra.Id, report.PassengerId);
        Assert.Equal(LostBaggageStatus.Reported, report.Status);
        Assert.Equal("TK483920", report.TagNumber);
        Assert.Equal("crvena", report.Color);
        Assert.Equal(Now, report.ReportedAtUtc);
        Assert.Equal($"LB{result.Id:D6}", result.ReferenceNumber);
    }

    [Fact]
    public async Task Create_UnknownFlight_ThrowsNotFound()
    {
        var d = await CreateDataAsync();

        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            Handler(d, d.Azra).Handle(ValidCommand(9999), CancellationToken.None));
    }

    [Fact]
    public async Task Create_FlightNotDepartedYet_ThrowsBusinessRule()
    {
        var d = await CreateDataAsync();

        var ex = await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            Handler(d, d.Azra).Handle(ValidCommand(d.Tomorrow.Id), CancellationToken.None));
        Assert.Equal("lostBaggage.flightNotDeparted", ex.Code);
    }

    [Fact]
    public async Task Create_SameTagOnSameFlightTwice_ThrowsBusinessRule()
    {
        var d = await CreateDataAsync();
        await Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id, "TK483920"), CancellationToken.None);

        // written differently, but it is the same tag after normalization
        var ex = await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id, "tk 483920"), CancellationToken.None));
        Assert.Equal("lostBaggage.duplicate", ex.Code);
    }

    [Fact]
    public async Task Create_WithoutTagTwice_OrSameTagByAnotherPassenger_IsAllowed()
    {
        var d = await CreateDataAsync();

        // two bags without a tag stub on the same flight
        await Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id, null), CancellationToken.None);
        await Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id, null), CancellationToken.None);
        // the duplicate rule is per passenger
        await Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id, "TK483920"), CancellationToken.None);
        await Handler(d, d.Nina).Handle(ValidCommand(d.Landed.Id, "TK483920"), CancellationToken.None);

        Assert.Equal(4, await d.Context.LostBaggageReports.CountAsync());
    }

    [Fact]
    public async Task DeleteFlight_WithReport_ThrowsConflict()
    {
        var d = await CreateDataAsync();
        await Handler(d, d.Azra).Handle(ValidCommand(d.Landed.Id), CancellationToken.None);

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new DeleteFlightCommandHandler(d.Context).Handle(new DeleteFlightCommand { Id = d.Landed.Id }, CancellationToken.None));
    }
}
