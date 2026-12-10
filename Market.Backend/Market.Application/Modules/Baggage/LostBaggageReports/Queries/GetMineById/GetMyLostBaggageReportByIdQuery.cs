namespace Market.Application.Modules.Baggage.LostBaggageReports.Queries.GetMineById;

/// <summary>
/// Details of one of the logged-in passenger's own reports.
/// </summary>
public sealed class GetMyLostBaggageReportByIdQuery : IRequest<GetMyLostBaggageReportByIdQueryDto>
{
    public int Id { get; set; }
}
