using Market.Application.Common.Exceptions;
using Market.Application.Modules.Flights.Airlines.Commands.Create;
using Market.Application.Modules.Flights.Airlines.Commands.Delete;
using Market.Application.Modules.Flights.Airlines.Commands.Update;
using Market.Application.Modules.Flights.Airlines.Queries.List;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.AirlineTests.UnitTests;

/// <summary>
/// Rules of the airline handlers and validators (issue #3), on an empty InMemory database.
/// </summary>
public class AirlineUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new (empty) database
            .Options;

        return new DatabaseContext(options, new FakeTimeProvider());
    }

    private static CreateAirlineCommand ValidCommand(string code = "TK", string name = "Turkish Airlines") => new()
    {
        IataCode = code,
        Name = name,
        MaxCompensationAmount = 3600m,
        SearchPeriodDays = 21
    };

    /// <summary>One flight of the airline, so the "airline has flights" rules can be tested.</summary>
    private static async Task AddFlightAsync(DatabaseContext context, int airlineId)
    {
        var city = new CityEntity { Name = "Sarajevo", Country = new CountryEntity { Name = "BiH", IsoCode = "BA" } };
        var sjj = new AirportEntity { Name = "Sarajevo", IataCode = "SJJ", City = city };
        var ist = new AirportEntity { Name = "Istanbul", IataCode = "IST", City = city };
        var departure = new DateTime(2026, 12, 15, 9, 0, 0, DateTimeKind.Utc);
        context.Flights.Add(new FlightEntity
        {
            FlightNumber = "TK1022",
            AirlineId = airlineId,
            DepartureAirport = sjj,
            ArrivalAirport = ist,
            DepartureTimeUtc = departure,
            ArrivalTimeUtc = departure.AddHours(2)
        });
        await context.SaveChangesAsync();
    }

    [Theory]
    [InlineData("TK", true)]
    [InlineData(" tk ", true)] // trimmed and upper-cased
    [InlineData("W6", true)]   // a digit is allowed
    [InlineData("T", false)]
    [InlineData("TKA", false)]
    [InlineData("T-", false)]
    public void Validator_IataCodeFormat(string code, bool isValid)
    {
        var result = new CreateAirlineCommandValidator().Validate(ValidCommand(code));

        Assert.Equal(isValid, !result.Errors.Any(e => e.PropertyName == nameof(CreateAirlineCommand.IataCode)));
    }

    [Theory]
    [InlineData(0, 21, nameof(CreateAirlineCommand.MaxCompensationAmount))]
    [InlineData(100_001, 21, nameof(CreateAirlineCommand.MaxCompensationAmount))]
    [InlineData(10.555, 21, nameof(CreateAirlineCommand.MaxCompensationAmount))] // 3 decimals
    [InlineData(3600, 0, nameof(CreateAirlineCommand.SearchPeriodDays))]
    [InlineData(3600, 91, nameof(CreateAirlineCommand.SearchPeriodDays))]
    public void Validator_AmountAndSearchPeriodLimits(double amount, int days, string invalidProperty)
    {
        var command = ValidCommand();
        command.MaxCompensationAmount = (decimal)amount;
        command.SearchPeriodDays = days;

        var result = new CreateAirlineCommandValidator().Validate(command);

        Assert.Contains(result.Errors, e => e.PropertyName == invalidProperty);
    }

    [Fact]
    public async Task CreateAirline_NormalizesCode_AndRejectsDuplicate()
    {
        using var context = GetInMemoryDbContext();
        var handler = new CreateAirlineCommandHandler(context);

        var id = await handler.Handle(ValidCommand(" tk ", "  Turkish Airlines "), CancellationToken.None);

        var airline = await context.Airlines.FindAsync(id);
        Assert.Equal("TK", airline!.IataCode);
        Assert.Equal("Turkish Airlines", airline.Name);
        await Assert.ThrowsAsync<MarketConflictException>(() =>
            handler.Handle(ValidCommand("TK", "Druga"), CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAirline_CodeCannotChangeWhileItHasFlights_ButOtherFieldsCan()
    {
        using var context = GetInMemoryDbContext();
        var id = await new CreateAirlineCommandHandler(context).Handle(ValidCommand(), CancellationToken.None);
        await AddFlightAsync(context, id);
        var handler = new UpdateAirlineCommandHandler(context);

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => handler.Handle(new UpdateAirlineCommand
        {
            Id = id, IataCode = "TX", Name = "Turkish Airlines", MaxCompensationAmount = 3600m, SearchPeriodDays = 21
        }, CancellationToken.None));

        // same code, new limits → allowed
        await handler.Handle(new UpdateAirlineCommand
        {
            Id = id, IataCode = "tk", Name = "Turkish Airlines", MaxCompensationAmount = 4000m, SearchPeriodDays = 14
        }, CancellationToken.None);

        var airline = await context.Airlines.FindAsync(id);
        Assert.Equal(4000m, airline!.MaxCompensationAmount);
        Assert.Equal(14, airline.SearchPeriodDays);
    }

    [Fact]
    public async Task DeleteAirline_WithFlights_ThrowsConflict_WithoutFlights_SoftDeletes()
    {
        using var context = GetInMemoryDbContext();
        var create = new CreateAirlineCommandHandler(context);
        var withFlights = await create.Handle(ValidCommand("TK"), CancellationToken.None);
        var withoutFlights = await create.Handle(ValidCommand("OS", "Austrian Airlines"), CancellationToken.None);
        await AddFlightAsync(context, withFlights);
        var handler = new DeleteAirlineCommandHandler(context);

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            handler.Handle(new DeleteAirlineCommand { Id = withFlights }, CancellationToken.None));

        await handler.Handle(new DeleteAirlineCommand { Id = withoutFlights }, CancellationToken.None);
        Assert.False(await context.Airlines.AnyAsync(x => x.Id == withoutFlights)); // hidden by the IsDeleted filter
    }

    [Fact]
    public async Task ListAirlines_FiltersBySearchAndHasFlights()
    {
        using var context = GetInMemoryDbContext();
        var create = new CreateAirlineCommandHandler(context);
        var tk = await create.Handle(ValidCommand("TK"), CancellationToken.None);
        await create.Handle(ValidCommand("OS", "Austrian Airlines"), CancellationToken.None);
        await AddFlightAsync(context, tk);
        var handler = new ListAirlinesQueryHandler(context);

        var withFlights = await handler.Handle(new ListAirlinesQuery { HasFlights = true }, CancellationToken.None);
        var search = await handler.Handle(new ListAirlinesQuery { Search = "austr" }, CancellationToken.None);

        var only = Assert.Single(withFlights.Items);
        Assert.Equal("TK", only.IataCode);
        Assert.Equal(1, only.FlightsCount);
        Assert.Equal("OS", Assert.Single(search.Items).IataCode);
    }
}
