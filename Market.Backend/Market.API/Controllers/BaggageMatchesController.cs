using Market.Application.Modules.Baggage.Matching.Commands.Decide;
using Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;
using Market.Shared.Constants;

namespace Market.API.Controllers;

/// <summary>
/// Matching lost reports with found baggage (#9). Only airport staff: passengers never see found items.
/// The employee confirms or rejects a suggestion (#10).
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Staff)]
public class BaggageMatchesController(ISender sender) : ControllerBase
{
    /// <summary>
    /// GET /BaggageMatches/suggestions?minScore=50&amp;airportId=1&amp;reportId=4 → suggestions, best score first
    /// </summary>
    [HttpGet("suggestions")]
    public async Task<PageResult<ListMatchSuggestionsQueryDto>> Suggestions([FromQuery] ListMatchSuggestionsQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }

    /// <summary>
    /// POST /BaggageMatches { reportId, foundBaggageId, decision: 1 = confirm | 2 = reject, note } → 201
    /// Confirm moves the report to "Matched"; 409 if the pair was already decided, the report is not open
    /// or the found item is already confirmed for another report.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<DecideMatchResult>> Decide(DecideMatchCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
