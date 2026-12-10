using Market.Application.Common;
using Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;
using Market.Application.Modules.Flights.Flights.Queries.List;
using Market.Domain.Entities.Baggage;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.LostBaggageTests.IntegrationTests;

/// <summary>
/// Reporting lost baggage through the API (issue #6). Flights come from DynamicDataSeeder
/// (demo flights from 3 days ago to 4 days ahead), the passenger is a demo customer.
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class LostBaggageReportIntegrationTests
{
    private const string PassengerEmail = "nina.bijedic@email.com";
    private const string PassengerPassword = "Customer123!";

    private readonly CustomWebApplicationFactory<Program> _factory;

    public LostBaggageReportIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private static object Body(int flightId, string? tag = null, string color = "zelena") => new
    {
        FlightId = flightId,
        TagNumber = tag,
        BaggageType = (int)BaggageType.Backpack,
        Color = color,
        Description = "Zeleni ranac, test.",
        // not part of the command: the server must ignore it and take the passenger from the token
        PassengerId = 1
    };

    /// <summary>A demo flight that departed before / departs after now.</summary>
    private static async Task<ListFlightsQueryDto> FindFlightAsync(HttpClient client, bool departed)
    {
        var now = Uri.EscapeDataString(DateTime.UtcNow.ToString("O"));
        var filter = departed ? $"departureToUtc={now}" : $"departureFromUtc={now}";
        var page = await client.GetFromJsonAsync<PageResult<ListFlightsQueryDto>>($"/Flights?{filter}&paging.pageSize=50");
        return page!.Items.First();
    }

    [Fact]
    public async Task Post_Anonymous_ShouldReturnUnauthorized()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("/LostBaggageReports", Body(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Passenger_ReportsLostBaggage_GetsReferenceAndStatusReported()
    {
        var client = await _factory.GetAuthenticatedClientAsync(PassengerEmail, PassengerPassword);
        var flight = await FindFlightAsync(client, departed: true);

        var response = await client.PostAsJsonAsync("/LostBaggageReports", Body(flight.Id, $"ZZ{Random.Shared.Next(100000, 999999)}"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<CreateLostBaggageReportResult>();
        Assert.NotNull(result);
        Assert.Equal(LostBaggageStatus.Reported, result.Status);
        Assert.Equal($"LB{result.Id:D6}", result.ReferenceNumber);

        // the passenger is the logged-in user, not the PassengerId from the body
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var report = await db.LostBaggageReports.FindAsync(result.Id);
        var ninaId = await db.Users.Where(u => u.Email == PassengerEmail).Select(u => u.Id).SingleAsync();
        Assert.Equal(ninaId, report!.PassengerId);
    }

    [Fact]
    public async Task Post_FlightNotDeparted_ShouldReturnConflict()
    {
        var client = await _factory.GetAuthenticatedClientAsync(PassengerEmail, PassengerPassword);
        var flight = await FindFlightAsync(client, departed: false);

        var response = await client.PostAsJsonAsync("/LostBaggageReports", Body(flight.Id));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidData_ShouldReturnBadRequestWithFieldErrors()
    {
        var client = await _factory.GetAuthenticatedClientAsync(PassengerEmail, PassengerPassword);

        var response = await client.PostAsJsonAsync("/LostBaggageReports", Body(0, tag: "X-1", color: ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("tagNumber", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("color", body, StringComparison.OrdinalIgnoreCase);
    }
}
