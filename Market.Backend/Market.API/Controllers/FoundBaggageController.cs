using Market.Application.Modules.Baggage.FoundBaggage.Commands.Create;
using Market.Application.Modules.Baggage.FoundBaggage.Commands.Delete;
using Market.Application.Modules.Baggage.FoundBaggage.Commands.Update;
using Market.Application.Modules.Baggage.FoundBaggage.Queries.GetById;
using Market.Application.Modules.Baggage.FoundBaggage.Queries.List;
using Market.Shared.Constants;

namespace Market.API.Controllers;

/// <summary>
/// Found baggage (#8). Only airport staff (employee or administrator) can see and change it:
/// a passenger must not browse found items, they report their own lost baggage instead (#6).
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Staff)]
public class FoundBaggageController(ISender sender) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<int>> Create(CreateFoundBaggageCommand command, CancellationToken ct)
    {
        int id = await sender.Send(command, ct);

        return CreatedAtAction(nameof(GetById), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    public async Task Update(int id, UpdateFoundBaggageCommand command, CancellationToken ct)
    {
        // ID from the route takes precedence
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }

    [HttpDelete("{id:int}")]
    public async Task Delete(int id, CancellationToken ct)
    {
        await sender.Send(new DeleteFoundBaggageCommand { Id = id }, ct);
        // no return -> 204 No Content
    }

    [HttpGet("{id:int}")]
    public async Task<GetFoundBaggageByIdQueryDto> GetById(int id, CancellationToken ct)
    {
        return await sender.Send(new GetFoundBaggageByIdQuery { Id = id }, ct); // NotFoundException -> 404
    }

    [HttpGet]
    public async Task<PageResult<ListFoundBaggageQueryDto>> List([FromQuery] ListFoundBaggageQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }
}
