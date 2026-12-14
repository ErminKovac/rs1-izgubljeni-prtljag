using Market.Application.Modules.Baggage.LostBaggageReports.Commands.ChangeStatus;
using Market.Application.Modules.Baggage.LostBaggageReports.Commands.Create;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;
using Market.Application.Modules.Baggage.LostBaggageReports.Queries.ListMine;
using Market.Shared.Constants;

namespace Market.API.Controllers;

/// <summary>
/// Lost baggage reports (#6). Any logged-in user can report their own lost baggage;
/// the passenger is taken from the token. "My reports" (#7) show only the passenger's own reports.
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

        // 201 Created + Location header pointing to the details of the new report
        return CreatedAtAction(nameof(GetMineById), new { id = result.Id }, result);
    }

    /// <summary>
    /// GET /LostBaggageReports/my?status=1&amp;search=LB000042&amp;paging.page=1 → the passenger's own reports
    /// </summary>
    [HttpGet("my")]
    public async Task<PageResult<ListMyLostBaggageReportsQueryDto>> ListMine([FromQuery] ListMyLostBaggageReportsQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }

    /// <summary>
    /// GET /LostBaggageReports/my/42 → details; someone else's report is 404, as if it did not exist
    /// </summary>
    [HttpGet("my/{id:int}")]
    public async Task<GetMyLostBaggageReportByIdQueryDto> GetMineById(int id, CancellationToken ct)
    {
        return await sender.Send(new GetMyLostBaggageReportByIdQuery { Id = id }, ct);
    }

    /// <summary>
    /// PUT /LostBaggageReports/42/status { newStatus, note } → 204; only staff (#11).
    /// A status that cannot follow the current one → 409; every change is written to the history.
    /// </summary>
    [HttpPut("{id:int}/status")]
    [Authorize(Policy = PolicyNames.Staff)]
    public async Task ChangeStatus(int id, ChangeLostBaggageStatusCommand command, CancellationToken ct)
    {
        // ID from the route takes precedence
        command.Id = id;
        await sender.Send(command, ct);
    }
}
