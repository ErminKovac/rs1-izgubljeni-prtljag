using Market.Application.Common;
using Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.ListMine;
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

    [Fact]
    public async Task MyReports_Anonymous_ShouldReturnUnauthorized()
    {
        var response = await _factory.CreateClient().GetAsync("/LostBaggageReports/my");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task MyReports_NewReportIsListedAndHasDetails_OtherPassengerGetsNotFound()
    {
        var nina = await _factory.GetAuthenticatedClientAsync(PassengerEmail, PassengerPassword);
        var flight = await FindFlightAsync(nina, departed: true);
        var tag = $"ZY{Random.Shared.Next(100000, 999999)}";

        var created = await nina.PostAsJsonAsync("/LostBaggageReports", Body(flight.Id, tag));
        var result = (await created.Content.ReadFromJsonAsync<CreateLostBaggageReportResult>())!;

        // Location of the new report points to its details
        Assert.EndsWith($"/LostBaggageReports/my/{result.Id}", created.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);

        var page = await nina.GetFromJsonAsync<PageResult<ListMyLostBaggageReportsQueryDto>>($"/LostBaggageReports/my?search={tag}");
        Assert.Equal(result.Id, Assert.Single(page!.Items).Id);

        var details = await nina.GetFromJsonAsync<GetMyLostBaggageReportByIdQueryDto>($"/LostBaggageReports/my/{result.Id}");
        Assert.Equal(tag, details!.TagNumber);
        Assert.Equal(LostBaggageStatus.Reported, details.Status);

        // Azra cannot open Nina's report and does not see it in her list
        var azra = await _factory.GetAuthenticatedClientAsync("azra.smajic@email.com", PassengerPassword);
        var forbidden = await azra.GetAsync($"/LostBaggageReports/my/{result.Id}");
        Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);

        var azraPage = await azra.GetFromJsonAsync<PageResult<ListMyLostBaggageReportsQueryDto>>($"/LostBaggageReports/my?search={tag}");
        Assert.Empty(azraPage!.Items);
    }

    [Fact]
    public async Task ChangeStatus_PassengerForbidden_StaffChangesIt_PassengerSeesHistory()
    {
        var nina = await _factory.GetAuthenticatedClientAsync(PassengerEmail, PassengerPassword);
        var flight = await FindFlightAsync(nina, departed: true);
        var created = await nina.PostAsJsonAsync("/LostBaggageReports", Body(flight.Id, $"ZX{Random.Shared.Next(100000, 999999)}"));
        var report = (await created.Content.ReadFromJsonAsync<CreateLostBaggageReportResult>())!;

        // a passenger cannot move their own report forward
        var own = await nina.PutAsJsonAsync($"/LostBaggageReports/{report.Id}/status", new { NewStatus = (int)LostBaggageStatus.Searching });
        Assert.Equal(HttpStatusCode.Forbidden, own.StatusCode);

        var employee = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail, CustomWebApplicationFactory<Program>.EmployeePassword);

        var skip = await employee.PutAsJsonAsync($"/LostBaggageReports/{report.Id}/status", new { NewStatus = (int)LostBaggageStatus.Delivered });
        Assert.Equal(HttpStatusCode.Conflict, skip.StatusCode);

        var ok = await employee.PutAsJsonAsync($"/LostBaggageReports/{report.Id}/status",
            new { NewStatus = (int)LostBaggageStatus.Searching, Note = "Provjera trake 3" });
        Assert.Equal(HttpStatusCode.NoContent, ok.StatusCode);

        var details = await nina.GetFromJsonAsync<GetMyLostBaggageReportByIdQueryDto>($"/LostBaggageReports/my/{report.Id}");
        Assert.Equal(LostBaggageStatus.Searching, details!.Status);
        Assert.Equal(2, details.StatusHistory.Count);
        Assert.Equal(StatusChangedBy.Staff, details.StatusHistory[1].ChangedBy);
        Assert.Equal("Provjera trake 3", details.StatusHistory[1].Note);
    }
}
