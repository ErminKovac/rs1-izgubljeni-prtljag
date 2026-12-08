using Market.Application.Common;
using Market.Application.Modules.Flights.Airlines.Queries.GetById;
using Market.Application.Modules.Flights.Airlines.Queries.List;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.AirlineTests.IntegrationTests;

/// <summary>
/// Airlines through the API (issue #3): authorization, validation, full CRUD and filters.
/// TK (id 1) comes from the seed and has flights.
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class AirlineIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public AirlineIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Post_Airline_NonAdmin_ShouldReturnForbidden()
    {
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);

        var response = await client.PostAsJsonAsync("/Airlines",
            new { IataCode = "ZZ", Name = "Test", MaxCompensationAmount = 1000m, SearchPeriodDays = 21 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_Airline_InvalidValues_ShouldReturnBadRequest()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        var response = await client.PostAsJsonAsync("/Airlines",
            new { IataCode = "ZZZ", Name = "", MaxCompensationAmount = 0m, SearchPeriodDays = 200 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CreatesUpdatesFindsAndDeletesAirline()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        var create = await client.PostAsJsonAsync("/Airlines",
            new { IataCode = "q9", Name = "Test Air", MaxCompensationAmount = 2500.50m, SearchPeriodDays = 21 });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var id = (await create.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];

        var duplicate = await client.PostAsJsonAsync("/Airlines",
            new { IataCode = "Q9", Name = "Opet", MaxCompensationAmount = 1000m, SearchPeriodDays = 21 });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var update = await client.PutAsJsonAsync($"/Airlines/{id}",
            new { IataCode = "Q8", Name = "Test Air 2", MaxCompensationAmount = 3000m, SearchPeriodDays = 14 });
        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);

        var airline = await client.GetFromJsonAsync<GetAirlineByIdQueryDto>($"/Airlines/{id}");
        Assert.Equal("Q8", airline!.IataCode);
        Assert.Equal(3000m, airline.MaxCompensationAmount);
        Assert.Equal(0, airline.FlightsCount);

        var list = await client.GetFromJsonAsync<PageResult<ListAirlinesQueryDto>>("/Airlines?search=test%20air&hasFlights=false");
        Assert.Contains(list!.Items, a => a.Id == id);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/Airlines/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/Airlines/{id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_AirlineWithFlights_ShouldReturnConflict()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        var response = await client.DeleteAsync("/Airlines/1"); // TK has seeded flights

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
