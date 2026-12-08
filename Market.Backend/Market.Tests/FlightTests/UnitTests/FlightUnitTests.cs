using Market.Application.Common.Exceptions;
using Market.Application.Modules.Flights.Flights.Commands.Create;
using Market.Application.Modules.Flights.Flights.Commands.Update;
using Market.Application.Modules.Flights.Flights.Queries.CheckNumber;
using Market.Application.Modules.Flights.Flights.Queries.List;
using Market.Application.Modules.Locations.Airports.Commands.Delete;
using Market.Domain.Entities.Flights;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.FlightTests.UnitTests;

/// <summary>
/// Rules of the flight handlers and validators (issue #4), on an empty InMemory database.
/// </summary>
public class FlightUnitTests
{
    private static readonly DateTime Departure = new(2026, 12, 15, 9, 40, 0, DateTimeKind.Utc);

    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new (empty) database
            .Options;

        return new DatabaseContext(options, new FakeTimeProvider());
    }

    /// <summary>Airline TK and the airports SJJ and IST, the minimum a flight needs.</summary>
    private static async Task<(AirlineEntity Airline, AirportEntity Sjj, AirportEntity Ist)> AddReferenceDataAsync(DatabaseContext context)
    {
        var country = new CountryEntity { Name = "Bosna i Hercegovina", IsoCode = "BA" };
        var city = new CityEntity { Name = "Sarajevo", Country = country };
        var sjj = new AirportEntity { Name = "Međunarodni aerodrom Sarajevo", IataCode = "SJJ", City = city };
        var ist = new AirportEntity { Name = "Aerodrom Istanbul", IataCode = "IST", City = city };
        var airline = new AirlineEntity { Name = "Turkish Airlines", IataCode = "TK", MaxCompensationAmount = 3600m, SearchPeriodDays = 21 };

        context.AddRange(sjj, ist, airline);
        await context.SaveChangesAsync();
        return (airline, sjj, ist);
    }

    private static CreateFlightCommand ValidCommand(int airlineId, int fromId, int toId, string number = "TK1022") => new()
    {
        FlightNumber = number,
        AirlineId = airlineId,
        DepartureAirportId = fromId,
        ArrivalAirportId = toId,
        DepartureTimeUtc = Departure,
        ArrivalTimeUtc = Departure.AddHours(2)
    };

    [Fact]
    public async Task Validator_SameDepartureAndArrivalAirport_Fails()
    {
        using var context = GetInMemoryDbContext();
        var validator = new CreateFlightCommandValidator(context);

        var result = await validator.ValidateAsync(ValidCommand(1, 5, 5));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateFlightCommand.ArrivalAirportId));
    }

    [Fact]
    public async Task Validator_ArrivalBeforeDeparture_Fails()
    {
        using var context = GetInMemoryDbContext();
        var validator = new CreateFlightCommandValidator(context);
        var command = ValidCommand(1, 1, 2);
        command.ArrivalTimeUtc = Departure.AddMinutes(-30);

        var result = await validator.ValidateAsync(command);

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateFlightCommand.ArrivalTimeUtc));
    }

    [Theory]
    [InlineData("TK1022", true)]
    [InlineData("tk 1022", true)]  // spaces and lower case are normalized
    [InlineData("W64321A", true)]  // airline code with a digit + letter suffix
    [InlineData("TK", false)]      // no digits
    [InlineData("TK12345", false)] // more than 4 digits
    [InlineData("T-1022", false)]
    public async Task Validator_FlightNumberFormat(string flightNumber, bool isValid)
    {
        using var context = GetInMemoryDbContext();
        var validator = new CreateFlightCommandValidator(context);

        var result = await validator.ValidateAsync(ValidCommand(1, 1, 2, flightNumber));

        Assert.Equal(isValid, !result.Errors.Any(e => e.PropertyName == nameof(CreateFlightCommand.FlightNumber)));
    }

    [Fact]
    public async Task CreateFlight_NormalizesFlightNumber()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var handler = new CreateFlightCommandHandler(context);

        var id = await handler.Handle(ValidCommand(airline.Id, sjj.Id, ist.Id, " tk 1022 "), CancellationToken.None);

        var flight = await context.Flights.FindAsync(id);
        Assert.NotNull(flight);
        Assert.Equal("TK1022", flight.FlightNumber);
    }

    [Fact]
    public async Task CreateFlight_NumberOfAnotherAirline_ThrowsBusinessRule()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var handler = new CreateFlightCommandHandler(context);

        // OS738 is an Austrian Airlines number, the selected airline is TK
        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            handler.Handle(ValidCommand(airline.Id, sjj.Id, ist.Id, "OS738"), CancellationToken.None));
    }

    [Fact]
    public async Task CreateFlight_SameNumberSameDay_ThrowsConflict_ButNextDayIsAllowed()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var handler = new CreateFlightCommandHandler(context);
        await handler.Handle(ValidCommand(airline.Id, sjj.Id, ist.Id), CancellationToken.None);

        // same number later on the same day → 409
        var sameDay = ValidCommand(airline.Id, sjj.Id, ist.Id);
        sameDay.DepartureTimeUtc = Departure.AddHours(5);
        sameDay.ArrivalTimeUtc = Departure.AddHours(7);
        await Assert.ThrowsAsync<MarketConflictException>(() => handler.Handle(sameDay, CancellationToken.None));

        // the next day it is a new flight
        var nextDay = ValidCommand(airline.Id, sjj.Id, ist.Id);
        nextDay.DepartureTimeUtc = Departure.AddDays(1);
        nextDay.ArrivalTimeUtc = Departure.AddDays(1).AddHours(2);
        Assert.True(await handler.Handle(nextDay, CancellationToken.None) > 0);
    }

    [Fact]
    public async Task UpdateFlight_KeepingItsOwnNumberAndDay_IsNotADuplicate()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var id = await new CreateFlightCommandHandler(context)
            .Handle(ValidCommand(airline.Id, sjj.Id, ist.Id), CancellationToken.None);

        // the flight is delayed by one hour: same number, same day, but it is the same flight
        await new UpdateFlightCommandHandler(context).Handle(new UpdateFlightCommand
        {
            Id = id,
            FlightNumber = "TK1022",
            AirlineId = airline.Id,
            DepartureAirportId = sjj.Id,
            ArrivalAirportId = ist.Id,
            DepartureTimeUtc = Departure.AddHours(1),
            ArrivalTimeUtc = Departure.AddHours(3)
        }, CancellationToken.None);

        var flight = await context.Flights.FindAsync(id);
        Assert.Equal(Departure.AddHours(1), flight!.DepartureTimeUtc);
    }

    [Fact]
    public async Task ListFlights_FiltersByAirportAsDepartureOrArrival_AndByDate()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var handler = new CreateFlightCommandHandler(context);
        await handler.Handle(ValidCommand(airline.Id, sjj.Id, ist.Id, "TK1022"), CancellationToken.None); // SJJ → IST
        var back = ValidCommand(airline.Id, ist.Id, sjj.Id, "TK1021");                                      // IST → SJJ, next day
        back.DepartureTimeUtc = Departure.AddDays(1);
        back.ArrivalTimeUtc = Departure.AddDays(1).AddHours(2);
        await handler.Handle(back, CancellationToken.None);

        var list = new ListFlightsQueryHandler(context);

        // SJJ is the departure of one flight and the arrival of the other → both
        var byAirport = await list.Handle(new ListFlightsQuery { AirportId = sjj.Id }, CancellationToken.None);
        Assert.Equal(2, byAirport.TotalItems);

        // only the first day
        var byDate = await list.Handle(new ListFlightsQuery
        {
            DepartureFromUtc = Departure.Date,
            DepartureToUtc = Departure.Date.AddDays(1)
        }, CancellationToken.None);
        Assert.Equal("TK1022", Assert.Single(byDate.Items).FlightNumber);
    }

    [Fact]
    public async Task DeleteAirport_UsedByFlight_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        await new CreateFlightCommandHandler(context)
            .Handle(ValidCommand(airline.Id, sjj.Id, ist.Id), CancellationToken.None);

        // IST is only the arrival airport, which also counts
        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new DeleteAirportCommandHandler(context).Handle(new DeleteAirportCommand { Id = ist.Id }, CancellationToken.None));
    }

    // ---- Issue #27: flight number already used on the same day (async validator) ----

    [Fact]
    public async Task Validator_SameNumberSameDay_FailsOnFlightNumber_ButNextDayPasses()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        await new CreateFlightCommandHandler(context).Handle(ValidCommand(airline.Id, sjj.Id, ist.Id), CancellationToken.None);
        var validator = new CreateFlightCommandValidator(context);

        // "tk 1022" later the same day is the same number after normalization
        var sameDay = ValidCommand(airline.Id, sjj.Id, ist.Id, "tk 1022");
        sameDay.DepartureTimeUtc = Departure.AddHours(5);
        sameDay.ArrivalTimeUtc = Departure.AddHours(7);
        var result = await validator.ValidateAsync(sameDay);
        var error = Assert.Single(result.Errors, e => e.PropertyName == nameof(CreateFlightCommand.FlightNumber));
        Assert.Equal("flight.numberTaken", error.ErrorCode);

        var nextDay = ValidCommand(airline.Id, sjj.Id, ist.Id);
        nextDay.DepartureTimeUtc = Departure.AddDays(1);
        nextDay.ArrivalTimeUtc = Departure.AddDays(1).AddHours(2);
        Assert.True((await validator.ValidateAsync(nextDay)).IsValid);
    }

    [Fact]
    public async Task UpdateValidator_FlightIsNotADuplicateOfItself()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var id = await new CreateFlightCommandHandler(context)
            .Handle(ValidCommand(airline.Id, sjj.Id, ist.Id), CancellationToken.None);

        var result = await new UpdateFlightCommandValidator(context).ValidateAsync(new UpdateFlightCommand
        {
            Id = id,
            FlightNumber = "TK1022",
            AirlineId = airline.Id,
            DepartureAirportId = sjj.Id,
            ArrivalAirportId = ist.Id,
            DepartureTimeUtc = Departure.AddHours(1),
            ArrivalTimeUtc = Departure.AddHours(3)
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task Validator_InvalidFormat_DoesNotQueryForDuplicates()
    {
        using var context = GetInMemoryDbContext();
        var validator = new CreateFlightCommandValidator(context);

        var result = await validator.ValidateAsync(ValidCommand(1, 1, 2, "T-1022"));

        // only the format error, not a second "already exists" message for the same field
        Assert.Single(result.Errors, e => e.PropertyName == nameof(CreateFlightCommand.FlightNumber));
    }

    [Fact]
    public async Task CheckNumber_ReportsTakenAndFree()
    {
        using var context = GetInMemoryDbContext();
        var (airline, sjj, ist) = await AddReferenceDataAsync(context);
        var id = await new CreateFlightCommandHandler(context)
            .Handle(ValidCommand(airline.Id, sjj.Id, ist.Id), CancellationToken.None);
        var handler = new CheckFlightNumberQueryHandler(context);

        var taken = await handler.Handle(new CheckFlightNumberQuery { FlightNumber = "tk1022", DepartureTimeUtc = Departure.AddHours(8) }, CancellationToken.None);
        var otherDay = await handler.Handle(new CheckFlightNumberQuery { FlightNumber = "TK1022", DepartureTimeUtc = Departure.AddDays(-1) }, CancellationToken.None);
        var itself = await handler.Handle(new CheckFlightNumberQuery { FlightNumber = "TK1022", DepartureTimeUtc = Departure, ExcludeFlightId = id }, CancellationToken.None);

        Assert.True(taken.IsTaken);
        Assert.Equal("TK1022", taken.FlightNumber);
        Assert.False(otherDay.IsTaken);
        Assert.False(itself.IsTaken);
    }
}
