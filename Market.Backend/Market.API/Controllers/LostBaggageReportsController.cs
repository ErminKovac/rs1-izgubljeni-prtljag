using Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;

namespace Market.API.Controllers;

/// <summary>
/// Lost baggage reports (#6). Any logged-in user can report their own lost baggage;
/// the passenger is taken from the token. "My reports" (list and details) come with #7.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize]
public class LostBaggageReportsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// POST /LostBaggageReports → 201 { id, referenceNumber, status, reportedAtUtc }
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CreateLostBaggageReportResult>> Create(CreateLostBaggageReportCommand command, CancellationToken ct)
    {
        var result = await sender.Send(command, ct);

        // 201 Created; the details endpoint (Location) is added with "My reports" (#7)
        return StatusCode(StatusCodes.Status201Created, result);
    }
}
