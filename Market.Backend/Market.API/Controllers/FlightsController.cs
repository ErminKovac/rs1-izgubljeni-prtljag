using Market.Application.Modules.Flights.Flights.Commands.Create;
using Market.Application.Modules.Flights.Flights.Commands.Delete;
using Market.Application.Modules.Flights.Flights.Commands.Update;
using Market.Application.Modules.Flights.Flights.Queries.CheckNumber;
using Market.Application.Modules.Flights.Flights.Queries.GetById;
using Market.Application.Modules.Flights.Flights.Queries.List;
using Market.Shared.Constants;

namespace Market.API.Controllers;

/// <summary>
/// Flights. Every logged-in user can read them (a passenger picks the flight in a lost baggage report),
/// only the administrator can change them.
/// </summary>
[ApiController]
[Route("[controller]")]
public class FlightsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<ActionResult<int>> Create(CreateFlightCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Update(int id, UpdateFlightCommand command, CancellationToken ct)
    {
        // ID from the route takes precedence
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task Delete(int id, CancellationToken ct)
    {
        await sender.Send(new DeleteFlightCommand { Id = id }, ct);
        // no return -> 204 No Content
    }

    [HttpGet("{id:int}")]
    public async Task<GetFlightByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        return await sender.Send(new GetFlightByIdQuery { Id = id }, ct); // NotFoundException -> 404
    }

    /// <summary>
    /// Issue #27: GET /Flights/check-number?flightNumber=TK1022&amp;departureTimeUtc=...&amp;excludeFlightId=5
    /// The flight form calls it while the admin types (Angular async validator).
    /// </summary>
    [HttpGet("check-number")]
    [Authorize(Policy = PolicyNames.Admin)]
    public async Task<CheckFlightNumberQueryDto> CheckNumber([FromQuery] CheckFlightNumberQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }

    [HttpGet]
    public async Task<PageResult<ListFlightsQueryDto>> List([FromQuery] ListFlightsQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }
}
