using Market.Application.Modules.Baggage.Matching.Queries.ListSuggestions;
using Market.Shared.Constants;

namespace Market.API.Controllers;

/// <summary>
/// Matching lost reports with found baggage (#9). Only airport staff: passengers never see found items.
/// Confirming or rejecting a suggestion comes with #10.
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
}
