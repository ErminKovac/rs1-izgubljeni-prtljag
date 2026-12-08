using Market.Application.Common;
using Market.Application.Modules.Baggage.FoundBaggage.Queries.GetById;
using Market.Application.Modules.Baggage.FoundBaggage.Queries.List;
using Market.Domain.Entities.Baggage;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.FoundBaggageTests.IntegrationTests;

/// <summary>
/// Found baggage through the API (issue #8): only staff (employee or admin), validation, full CRUD and filters.
/// Airport ids are the fixed ids from StaticDataSeeder (SJJ = 1).
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class FoundBaggageIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public FoundBaggageIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static object Body(string color = "crvena", DateTime? foundAt = null) => new
    {
        AirportId = 1,
        TagNumber = "TK 998877",
        BaggageType = (int)BaggageType.Suitcase,
        Color = color,
        Description = "Tvrdi kofer, test.",
        FoundAtUtc = foundAt ?? DateTime.UtcNow.AddHours(-2)
    };

    [Fact]
    public async Task Get_FoundBaggage_Passenger_ShouldReturnForbidden()
    {
        // nina.bijedic@email.com is a demo passenger (no employee/admin flag)
        var client = await _factory.GetAuthenticatedClientAsync("nina.bijedic@email.com", "Customer123!");

        var response = await client.GetAsync("/FoundBaggage");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_FoundBaggage_InFuture_ShouldReturnBadRequest()
    {
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);

        var response = await client.PostAsJsonAsync("/FoundBaggage", Body(foundAt: DateTime.UtcNow.AddDays(2)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Employee_CreatesUpdatesFiltersAndDeletesFoundBaggage()
    {
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);

        // Create
        var createResponse = await client.PostAsJsonAsync("/FoundBaggage", Body(color: "narandžasta"));
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var id = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];

        // Update the colour
        var updateResponse = await client.PutAsJsonAsync($"/FoundBaggage/{id}", Body(color: "Narandžasto-bijela"));
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var item = await client.GetFromJsonAsync<GetFoundBaggageByIdQueryDto>($"/FoundBaggage/{id}");
        Assert.NotNull(item);
        Assert.Equal("TK998877", item.TagNumber);
        Assert.Equal("SJJ", item.AirportIataCode);
        Assert.Equal("Employee Market", item.RecordedByName);

        // Filters: airport + type + colour (part of the word, other case)
        var list = await client.GetFromJsonAsync<PageResult<ListFoundBaggageQueryDto>>(
            $"/FoundBaggage?airportId=1&baggageType={(int)BaggageType.Suitcase}&color=narandž");
        Assert.NotNull(list);
        Assert.Contains(list.Items, x => x.Id == id);

        // Delete → 204, then 404
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/FoundBaggage/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/FoundBaggage/{id}")).StatusCode);
    }
}
