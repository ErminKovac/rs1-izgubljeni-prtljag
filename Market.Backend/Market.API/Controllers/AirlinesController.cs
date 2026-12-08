using Market.Application.Modules.Flights.Airlines.Queries.List;

namespace Market.API.Controllers;

/// <summary>
/// Airlines (reference data). For now only the list, used by the flight pages (issue #4);
/// create/update/delete for the administrator come with issue #3.
/// </summary>
[ApiController]
[Route("[controller]")]
public class AirlinesController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<ListAirlinesQueryDto>> List([FromQuery] ListAirlinesQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }
}
