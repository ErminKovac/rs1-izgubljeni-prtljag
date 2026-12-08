using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.Baggage.FoundBaggage.Commands.Create;
using Market.Application.Modules.Baggage.FoundBaggage.Commands.Delete;
using Market.Application.Modules.Baggage.FoundBaggage.Queries.List;
using Market.Application.Modules.Flights.Flights.Commands.Delete;
using Market.Domain.Entities.Baggage;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.FoundBaggageTests.UnitTests;

/// <summary>
/// Rules of the found baggage handlers and validators (issue #8), on an empty InMemory database.
/// </summary>
public class FoundBaggageUnitTests
{
    private static readonly DateTime Now = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Logged-in airport employee for the handlers (IAppCurrentUser without HTTP).</summary>
    private sealed class FakeCurrentUser(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => "employee@test.local";
        public bool IsAuthenticated => true;
        public bool IsAdmin => false;
        public bool IsManager => false;
        public bool IsEmployee => true;
        public bool IsCourier => false;
        public int? AirportId => 1;
    }

    private sealed record Data(DatabaseContext Context, MarketUserEntity Employee, AirportEntity Sjj, AirportEntity Ist, AirportEntity Vie, FlightEntity SjjIst);

    private static async Task<Data> CreateDataAsync()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new (empty) database
            .Options;
        var context = new DatabaseContext(options, new FakeTimeProvider(Now));

        var city = new CityEntity { Name = "Sarajevo", Country = new CountryEntity { Name = "BiH", IsoCode = "BA" } };
        var sjj = new AirportEntity { Name = "Sarajevo", IataCode = "SJJ", City = city };
        var ist = new AirportEntity { Name = "Istanbul", IataCode = "IST", City = city };
        var vie = new AirportEntity { Name = "Beč", IataCode = "VIE", City = city };
        var employee = new MarketUserEntity { Firstname = "Amra", Lastname = "Službenik", Email = "e@test.local", IsEmployee = true };
        var flight = new FlightEntity
        {
            FlightNumber = "TK1022",
            Airline = new AirlineEntity { IataCode = "TK", Name = "Turkish Airlines" },
            DepartureAirport = sjj,
            ArrivalAirport = ist,
            DepartureTimeUtc = Now.AddHours(-5),
            ArrivalTimeUtc = Now.AddHours(-3)
        };

        context.AddRange(vie, employee, flight);
        await context.SaveChangesAsync();
        return new Data(context, employee, sjj, ist, vie, flight);
    }

    private static CreateFoundBaggageCommand ValidCommand(int airportId, int? flightId = null) => new()
    {
        AirportId = airportId,
        FlightId = flightId,
        TagNumber = "tk 123 456",
        BaggageType = BaggageType.Suitcase,
        Color = " crvena ",
        Description = "Tvrdi kofer s četiri točkića.",
        FoundAtUtc = Now.AddHours(-1)
    };

    [Fact]
    public void Validator_FoundInFuture_Fails()
    {
        var validator = new CreateFoundBaggageCommandValidator(new FakeTimeProvider(Now));
        var command = ValidCommand(1);
        command.FoundAtUtc = Now.AddDays(1);

        var result = validator.Validate(command);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateFoundBaggageCommand.FoundAtUtc));
    }

    [Theory]
    [InlineData(null, true)]          // the tag is optional
    [InlineData("TK123456", true)]
    [InlineData("0235 118 842", true)] // spaces are removed
    [InlineData("TK1", false)]         // too short
    [InlineData("TK-123456", false)]   // only letters and digits
    public void Validator_TagNumberFormat(string? tag, bool isValid)
    {
        var validator = new CreateFoundBaggageCommandValidator(new FakeTimeProvider(Now));
        var command = ValidCommand(1);
        command.TagNumber = tag;

        var result = validator.Validate(command);

        Assert.Equal(isValid, !result.Errors.Any(e => e.PropertyName == nameof(CreateFoundBaggageCommand.TagNumber)));
    }

    [Fact]
    public void Validator_UnknownBaggageType_Fails()
    {
        var validator = new CreateFoundBaggageCommandValidator(new FakeTimeProvider(Now));
        var command = ValidCommand(1);
        command.BaggageType = (BaggageType)42;

        var result = validator.Validate(command);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateFoundBaggageCommand.BaggageType));
    }

    [Fact]
    public async Task Create_SetsRecordedByFromLoggedInUser_AndNormalizes()
    {
        var d = await CreateDataAsync();
        var handler = new CreateFoundBaggageCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id));

        var id = await handler.Handle(ValidCommand(d.Ist.Id, d.SjjIst.Id), CancellationToken.None);

        var baggage = await d.Context.FoundBaggage.FindAsync(id);
        Assert.NotNull(baggage);
        Assert.Equal(d.Employee.Id, baggage.RecordedById);
        Assert.Equal("TK123456", baggage.TagNumber);
        Assert.Equal("crvena", baggage.Color);
    }

    [Fact]
    public async Task Create_FlightThatDoesNotTouchTheAirport_ThrowsBusinessRule()
    {
        var d = await CreateDataAsync();
        var handler = new CreateFoundBaggageCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id));

        // TK1022 flies SJJ → IST, the bag cannot be found in Vienna with that flight
        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            handler.Handle(ValidCommand(d.Vie.Id, d.SjjIst.Id), CancellationToken.None));
    }

    [Fact]
    public async Task Create_UnknownAirport_ThrowsNotFound()
    {
        var d = await CreateDataAsync();
        var handler = new CreateFoundBaggageCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id));

        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            handler.Handle(ValidCommand(999), CancellationToken.None));
    }

    [Fact]
    public async Task List_FiltersByAirportTypeColorAndDate()
    {
        var d = await CreateDataAsync();
        var create = new CreateFoundBaggageCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id));
        await create.Handle(ValidCommand(d.Sjj.Id), CancellationToken.None); // red suitcase, SJJ, today

        var backpack = ValidCommand(d.Sjj.Id);
        backpack.BaggageType = BaggageType.Backpack;
        backpack.Color = "Tamnoplava";
        backpack.FoundAtUtc = Now.AddDays(-2);
        await create.Handle(backpack, CancellationToken.None);

        await create.Handle(ValidCommand(d.Vie.Id), CancellationToken.None); // red suitcase, VIE

        var list = new ListFoundBaggageQueryHandler(d.Context);

        var atSjj = await list.Handle(new ListFoundBaggageQuery { AirportId = d.Sjj.Id }, CancellationToken.None);
        Assert.Equal(2, atSjj.TotalItems);

        var blue = await list.Handle(new ListFoundBaggageQuery { Color = "PLAV" }, CancellationToken.None);
        Assert.Equal(BaggageType.Backpack, Assert.Single(blue.Items).BaggageType);

        var suitcasesToday = await list.Handle(new ListFoundBaggageQuery
        {
            BaggageType = BaggageType.Suitcase,
            FoundFromUtc = Now.Date,
            FoundToUtc = Now.Date.AddDays(1)
        }, CancellationToken.None);
        Assert.Equal(2, suitcasesToday.TotalItems);
    }

    [Fact]
    public async Task Delete_SoftDeletes()
    {
        var d = await CreateDataAsync();
        var id = await new CreateFoundBaggageCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id))
            .Handle(ValidCommand(d.Sjj.Id), CancellationToken.None);

        await new DeleteFoundBaggageCommandHandler(d.Context).Handle(new DeleteFoundBaggageCommand { Id = id }, CancellationToken.None);

        Assert.False(await d.Context.FoundBaggage.AnyAsync(x => x.Id == id));
        Assert.True((await d.Context.FoundBaggage.IgnoreQueryFilters().SingleAsync(x => x.Id == id)).IsDeleted);
    }

    [Fact]
    public async Task DeleteFlight_WithFoundBaggage_ThrowsConflict()
    {
        var d = await CreateDataAsync();
        await new CreateFoundBaggageCommandHandler(d.Context, new FakeCurrentUser(d.Employee.Id))
            .Handle(ValidCommand(d.Ist.Id, d.SjjIst.Id), CancellationToken.None);

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new DeleteFlightCommandHandler(d.Context).Handle(new DeleteFlightCommand { Id = d.SjjIst.Id }, CancellationToken.None));
    }
}
