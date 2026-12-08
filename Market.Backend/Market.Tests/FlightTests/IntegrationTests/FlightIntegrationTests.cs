using Market.Application.Common;
using Market.Application.Modules.Flights.Flights.Queries.GetById;
using Market.Application.Modules.Flights.Flights.Queries.List;
using System.Net;
using System.Net.Http.Json;

namespace Market.Tests.FlightTests.IntegrationTests;

/// <summary>
/// Flights through the API (issue #4): authorization, validation, full CRUD and filters.
/// Airline and airport ids are the fixed ids from StaticDataSeeder (TK = 1, SJJ = 1, IST = 9).
/// </summary>
[Collection(IntegrationTestCollection.Name)]
public class FlightIntegrationTests
{
    private readonly CustomWebApplicationFactory<Program> _factory;

    public FlightIntegrationTests(CustomWebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Get_Flights_Anonymous_ShouldReturnUnauthorized()
    {
        var client = _factory.CreateClient(); // no Bearer token

        var response = await client.GetAsync("/Flights");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Post_Flight_NonAdmin_ShouldReturnForbidden()
    {
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);

        var response = await client.PostAsJsonAsync("/Flights", new
        {
            FlightNumber = "TK1",
            AirlineId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 9,
            DepartureTimeUtc = new DateTime(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2027, 3, 1, 11, 0, 0, DateTimeKind.Utc)
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Post_Flight_SameAirports_ShouldReturnBadRequest()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        var response = await client.PostAsJsonAsync("/Flights", new
        {
            FlightNumber = "TK2",
            AirlineId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 1,
            DepartureTimeUtc = new DateTime(2027, 3, 1, 9, 0, 0, DateTimeKind.Utc),
            ArrivalTimeUtc = new DateTime(2027, 3, 1, 11, 0, 0, DateTimeKind.Utc)
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CreatesUpdatesFindsAndDeletesFlight()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin
        var departure = new DateTime(2027, 5, 10, 9, 40, 0, DateTimeKind.Utc);

        // Create
        var createResponse = await client.PostAsJsonAsync("/Flights", new
        {
            FlightNumber = "tk 9001",
            AirlineId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 9,
            DepartureTimeUtc = departure,
            ArrivalTimeUtc = departure.AddHours(2)
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var id = (await createResponse.Content.ReadFromJsonAsync<Dictionary<string, int>>())!["id"];

        // Update: one hour later
        var updateResponse = await client.PutAsJsonAsync($"/Flights/{id}", new
        {
            FlightNumber = "TK9001",
            AirlineId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 9,
            DepartureTimeUtc = departure.AddHours(1),
            ArrivalTimeUtc = departure.AddHours(3)
        });
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        var flight = await client.GetFromJsonAsync<GetFlightByIdQueryDto>($"/Flights/{id}");
        Assert.NotNull(flight);
        Assert.Equal("TK9001", flight.FlightNumber);
        Assert.Equal("SJJ", flight.DepartureAirportIataCode);
        Assert.Equal("IST", flight.ArrivalAirportIataCode);
        Assert.Equal(departure.AddHours(1), flight.DepartureTimeUtc);

        // List with filters: airline + airport + that day
        var from = departure.Date.ToString("O");
        var to = departure.Date.AddDays(1).ToString("O");
        var list = await client.GetFromJsonAsync<PageResult<ListFlightsQueryDto>>(
            $"/Flights?airlineId=1&airportId=9&departureFromUtc={Uri.EscapeDataString(from)}&departureToUtc={Uri.EscapeDataString(to)}");
        Assert.NotNull(list);
        Assert.Contains(list.Items, f => f.Id == id);

        // Delete → 204, then 404
        var deleteResponse = await client.DeleteAsync($"/Flights/{id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        var getAfterDelete = await client.GetAsync($"/Flights/{id}");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    public async Task Delete_AirportUsedByFlights_ShouldReturnConflict()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin

        // SJJ (id 1) has demo flights from DynamicDataSeeder
        var response = await client.DeleteAsync("/Airports/1");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_Flight_NumberTakenSameDay_ShouldReturnBadRequestOnField_AndCheckNumberSaysTaken()
    {
        var client = await _factory.GetAuthenticatedClientAsync(); // admin
        var departure = new DateTime(2027, 6, 20, 9, 40, 0, DateTimeKind.Utc);
        var flight = new
        {
            FlightNumber = "TK9077",
            AirlineId = 1,
            DepartureAirportId = 1,
            ArrivalAirportId = 9,
            DepartureTimeUtc = departure,
            ArrivalTimeUtc = departure.AddHours(2)
        };
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/Flights", flight)).StatusCode);

        // what the form asks while typing
        var time = Uri.EscapeDataString(departure.AddHours(6).ToString("O"));
        var check = await client.GetFromJsonAsync<Dictionary<string, object>>($"/Flights/check-number?flightNumber=tk9077&departureTimeUtc={time}");
        Assert.Equal("True", check!["isTaken"].ToString());

        // saving anyway → 400 with an error on the flightNumber field
        var again = await client.PostAsJsonAsync("/Flights", flight with { DepartureTimeUtc = departure.AddHours(6), ArrivalTimeUtc = departure.AddHours(8) });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
        Assert.Contains("flightNumber", await again.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CheckNumber_NonAdmin_ShouldReturnForbidden()
    {
        var client = await _factory.GetAuthenticatedClientAsync(
            CustomWebApplicationFactory<Program>.EmployeeEmail,
            CustomWebApplicationFactory<Program>.EmployeePassword);
        var time = Uri.EscapeDataString(new DateTime(2027, 6, 20, 9, 0, 0, DateTimeKind.Utc).ToString("O"));

        var response = await client.GetAsync($"/Flights/check-number?flightNumber=TK1&departureTimeUtc={time}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
