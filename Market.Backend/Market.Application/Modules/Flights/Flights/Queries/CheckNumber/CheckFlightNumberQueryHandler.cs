using Market.Application.Modules.Flights.Flights.Common;

namespace Market.Application.Modules.Flights.Flights.Queries.CheckNumber;

/// <summary>
/// Answers "is this number free on that day?" with the same rule the create/update validators use
/// (<see cref="FlightRules.IsFlightNumberTakenAsync"/>), so the form and the server can never disagree.
/// </summary>
public sealed class CheckFlightNumberQueryHandler(IAppDbContext ctx)
    : IRequestHandler<CheckFlightNumberQuery, CheckFlightNumberQueryDto>
{
    public async Task<CheckFlightNumberQueryDto> Handle(CheckFlightNumberQuery request, CancellationToken ct)
    {
        var number = FlightEntity.NormalizeFlightNumber(request.FlightNumber);

        return new CheckFlightNumberQueryDto
        {
            FlightNumber = number,
            IsTaken = await FlightRules.IsFlightNumberTakenAsync(
                ctx, number, request.DepartureTimeUtc, request.ExcludeFlightId, ct)
        };
    }
}
