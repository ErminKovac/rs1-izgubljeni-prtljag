using Market.Application.Abstractions;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.Identity.Users.Commands.UpdateRoles;
using Market.Application.Modules.Identity.Users.Common;
using Market.Application.Modules.Identity.Users.Queries.List;
using Market.Application.Modules.Locations.Airports.Commands.Delete;
using Market.Domain.Entities.Identity;
using Market.Domain.Entities.Locations;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.UserTests.UnitTests;

/// <summary>
/// Assigning roles (issue #5), on an empty InMemory database.
/// </summary>
public class UserRolesUnitTests
{
    private static DatabaseContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Each test gets a new (empty) database
            .Options;

        return new DatabaseContext(options, new FakeTimeProvider());
    }

    private sealed class FakeAdmin(int userId) : IAppCurrentUser
    {
        public int? UserId => userId;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => true;
        public bool IsManager => false;
        public bool IsEmployee => false;
        public bool IsCourier => false;
        public int? AirportId => null;
    }

    private static MarketUserEntity User(string email, bool admin = false, bool courier = false, int? airportId = null) => new()
    {
        Firstname = "Test",
        Lastname = email,
        Email = email,
        PasswordHash = "x",
        IsAdmin = admin,
        IsCourier = courier,
        IsEmployee = airportId.HasValue,
        AirportId = airportId
    };

    private static async Task<(MarketUserEntity Admin, MarketUserEntity Passenger, AirportEntity Sjj)> SeedAsync(DatabaseContext context)
    {
        var sjj = new AirportEntity
        {
            Name = "Sarajevo", IataCode = "SJJ",
            City = new CityEntity { Name = "Sarajevo", Country = new CountryEntity { Name = "BiH", IsoCode = "BA" } }
        };
        var admin = User("admin@x", admin: true);
        var passenger = User("putnik@x");
        context.AddRange(sjj, admin, passenger);
        await context.SaveChangesAsync();
        return (admin, passenger, sjj);
    }

    [Fact]
    public void Validator_EmployeeNeedsAirport_AndCannotBeCourier()
    {
        var validator = new UpdateUserRolesCommandValidator();

        var noAirport = validator.Validate(new UpdateUserRolesCommand { Id = 1, IsEmployee = true });
        var both = validator.Validate(new UpdateUserRolesCommand { Id = 1, IsEmployee = true, IsCourier = true, AirportId = 1 });
        var airportWithoutEmployee = validator.Validate(new UpdateUserRolesCommand { Id = 1, IsCourier = true, AirportId = 1 });
        var ok = validator.Validate(new UpdateUserRolesCommand { Id = 1, IsEmployee = true, IsAdmin = true, AirportId = 1 });

        Assert.Contains(noAirport.Errors, e => e.PropertyName == nameof(UpdateUserRolesCommand.AirportId));
        Assert.Contains(both.Errors, e => e.PropertyName == nameof(UpdateUserRolesCommand.IsCourier));
        Assert.Contains(airportWithoutEmployee.Errors, e => e.PropertyName == nameof(UpdateUserRolesCommand.AirportId));
        Assert.True(ok.IsValid); // an administrator can also work at an airport
    }

    [Fact]
    public async Task UpdateRoles_MakesEmployee_AndRaisesTokenVersion()
    {
        using var context = GetInMemoryDbContext();
        var (admin, passenger, sjj) = await SeedAsync(context);
        var versionBefore = passenger.TokenVersion;

        await new UpdateUserRolesCommandHandler(context, new FakeAdmin(admin.Id)).Handle(
            new UpdateUserRolesCommand { Id = passenger.Id, IsEmployee = true, AirportId = sjj.Id }, CancellationToken.None);

        var user = await context.Users.FindAsync(passenger.Id);
        Assert.True(user!.IsEmployee);
        Assert.Equal(sjj.Id, user.AirportId);
        Assert.Equal(versionBefore + 1, user.TokenVersion); // old tokens (without the role) stop working
    }

    [Fact]
    public async Task UpdateRoles_SameRoles_DoesNotLogTheUserOut()
    {
        using var context = GetInMemoryDbContext();
        var (admin, passenger, _) = await SeedAsync(context);

        await new UpdateUserRolesCommandHandler(context, new FakeAdmin(admin.Id)).Handle(
            new UpdateUserRolesCommand { Id = passenger.Id }, CancellationToken.None);

        Assert.Equal(0, (await context.Users.FindAsync(passenger.Id))!.TokenVersion);
    }

    [Fact]
    public async Task UpdateRoles_OwnRoles_ThrowsBusinessRule()
    {
        using var context = GetInMemoryDbContext();
        var (admin, _, _) = await SeedAsync(context);

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() =>
            new UpdateUserRolesCommandHandler(context, new FakeAdmin(admin.Id)).Handle(
                new UpdateUserRolesCommand { Id = admin.Id, IsAdmin = false }, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateRoles_UnknownAirport_ThrowsNotFound()
    {
        using var context = GetInMemoryDbContext();
        var (admin, passenger, _) = await SeedAsync(context);

        await Assert.ThrowsAsync<MarketNotFoundException>(() =>
            new UpdateUserRolesCommandHandler(context, new FakeAdmin(admin.Id)).Handle(
                new UpdateUserRolesCommand { Id = passenger.Id, IsEmployee = true, AirportId = 999 }, CancellationToken.None));
    }

    [Fact]
    public async Task ListUsers_FiltersByRole()
    {
        using var context = GetInMemoryDbContext();
        var (_, _, sjj) = await SeedAsync(context);
        context.Users.AddRange(User("kurir@x", courier: true), User("sluzbenik@x", airportId: sjj.Id));
        await context.SaveChangesAsync();
        var handler = new ListUsersQueryHandler(context);

        async Task<string[]> EmailsAsync(UserRole role) =>
            (await handler.Handle(new ListUsersQuery { Role = role }, CancellationToken.None)).Items.Select(x => x.Email).ToArray();

        Assert.Equal(["admin@x"], await EmailsAsync(UserRole.Admin));
        Assert.Equal(["kurir@x"], await EmailsAsync(UserRole.Courier));
        Assert.Equal(["sluzbenik@x"], await EmailsAsync(UserRole.Employee));
        Assert.Equal(["putnik@x"], await EmailsAsync(UserRole.Passenger));

        var employee = (await handler.Handle(new ListUsersQuery { AirportId = sjj.Id }, CancellationToken.None)).Items.Single();
        Assert.Equal("SJJ", employee.AirportIataCode);
    }

    [Fact]
    public async Task DeleteAirport_WithEmployees_ThrowsConflict()
    {
        using var context = GetInMemoryDbContext();
        var (_, _, sjj) = await SeedAsync(context);
        context.Users.Add(User("sluzbenik@x", airportId: sjj.Id)); // the airport has no flights, only an employee
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<MarketConflictException>(() =>
            new DeleteAirportCommandHandler(context).Handle(new DeleteAirportCommand { Id = sjj.Id }, CancellationToken.None));
    }
}
