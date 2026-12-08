using Market.Application.Common;
using Market.Application.Modules.Identity.Users.Common;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Market.Tests.UserTests.IntegrationTests;

/// <summary>
/// Roles through the API (issue #5): seeded users of every role, claims in the token, policies and role assignment.
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class UserRolesIntegrationTests
{
    private const string CourierEmail = "courier@market.local";
    private const string CourierPassword = "Courier123!";

    private readonly CustomWebApplicationFactory<Program> _factory;

    public UserRolesIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static JwtSecurityToken ReadToken(HttpClient client) =>
        new JwtSecurityTokenHandler().ReadJwtToken(client.DefaultRequestHeaders.Authorization!.Parameter);

    [Fact]
    public async Task Seeder_CreatesUsersForEveryRole()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        foreach (var role in Enum.GetValues<UserRole>())
        {
            var page = await client.GetFromJsonAsync<PageResult<UserRolesDto>>($"/Users?role={(int)role}");
            Assert.True(page!.Items.Count > 0, $"No seeded user with role {role}.");
        }
    }

    [Fact]
    public async Task Tokens_ContainRoleClaims()
    {
        var employee = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);
        var courier = await _factory.GetAuthenticatedClientAsync(CourierEmail, CourierPassword);

        var employeeToken = ReadToken(employee);
        var courierToken = ReadToken(courier);

        Assert.Equal("true", employeeToken.Claims.First(c => c.Type == "is_employee").Value);
        Assert.Equal("1", employeeToken.Claims.First(c => c.Type == "airport_id").Value); // SJJ
        Assert.Equal("true", courierToken.Claims.First(c => c.Type == "is_courier").Value);
        Assert.DoesNotContain(courierToken.Claims, c => c.Type == "airport_id");
    }

    [Fact]
    public async Task Policies_CourierIsNotStaff_AndOnlyAdminSeesUsers()
    {
        var courier = await _factory.GetAuthenticatedClientAsync(CourierEmail, CourierPassword);
        var employee = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);

        Assert.Equal(HttpStatusCode.Forbidden, (await courier.GetAsync("/FoundBaggage")).StatusCode); // Staff policy
        Assert.Equal(HttpStatusCode.OK, (await employee.GetAsync("/FoundBaggage")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await employee.GetAsync("/Users")).StatusCode); // Admin policy
    }

    [Fact]
    public async Task Admin_MakesPassengerAnEmployee_OldTokenStopsWorking_NewLoginHasTheRole()
    {
        // A seeded passenger that no other test logs in with
        const string email = "azra.smajic@email.com";
        var admin = await _factory.GetAuthenticatedClientAsync();
        var page = await admin.GetFromJsonAsync<PageResult<UserRolesDto>>($"/Users?search={email}");
        var user = Assert.Single(page!.Items);

        // the passenger is logged in before the change
        var anonymous = _factory.CreateClient();
        var login = await anonymous.PostAsJsonAsync("api/auth/login", new { Email = email, Password = "Customer123!" });
        var oldToken = (await login.Content.ReadFromJsonAsync<Dictionary<string, object>>())!["accessToken"].ToString();

        // invalid combination → 400
        var invalid = await admin.PutAsJsonAsync($"/Users/{user.Id}/roles", new { IsEmployee = true, IsCourier = true, AirportId = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        var update = await admin.PutAsJsonAsync($"/Users/{user.Id}/roles", new { IsEmployee = true, AirportId = 2 });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var withOldToken = _factory.CreateClient();
        withOldToken.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", oldToken);
        Assert.Equal(HttpStatusCode.Unauthorized, (await withOldToken.GetAsync("/Airlines")).StatusCode);

        var newLogin = await anonymous.PostAsJsonAsync("api/auth/login", new { Email = email, Password = "Customer123!" });
        var newToken = new JwtSecurityTokenHandler().ReadJwtToken(
            (await newLogin.Content.ReadFromJsonAsync<Dictionary<string, object>>())!["accessToken"].ToString());
        Assert.Equal("2", newToken.Claims.First(c => c.Type == "airport_id").Value);

        // back to passenger, so other runs start from the same data
        Assert.Equal(HttpStatusCode.NoContent,
            (await admin.PutAsJsonAsync($"/Users/{user.Id}/roles", new { IsEmployee = false })).StatusCode);
    }

    [Fact]
    public async Task Admin_CannotChangeOwnRoles()
    {
        var admin = await _factory.GetAuthenticatedClientAsync();
        var adminId = ReadToken(admin).Subject;

        var response = await admin.PutAsJsonAsync($"/Users/{adminId}/roles", new { IsAdmin = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
