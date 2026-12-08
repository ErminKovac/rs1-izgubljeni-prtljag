namespace Market.Application.Modules.Flights.Flights.Queries.List;

public sealed class ListFlightsQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListFlightsQuery, PageResult<ListFlightsQueryDto>>
{
    public async Task<PageResult<ListFlightsQueryDto>> Handle(ListFlightsQuery request, CancellationToken ct)
    {
        // Filters are added to the IQueryable one by one; EF turns them into one SQL WHERE
        // and PageResult adds COUNT + OFFSET/FETCH, so filtering and paging run in the database.
        var q = ctx.Flights.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            // flight numbers are stored normalized, so the search term is normalized the same way
            var term = FlightEntity.NormalizeFlightNumber(request.Search);
            q = q.Where(x => x.FlightNumber.Contains(term));
        }

        if (request.AirlineId is not null)
        {
            q = q.Where(x => x.AirlineId == request.AirlineId);
        }

        if (request.AirportId is not null)
        {
            q = q.Where(x => x.DepartureAirportId == request.AirportId || x.ArrivalAirportId == request.AirportId);
        }

        if (request.DepartureFromUtc is not null)
        {
            q = q.Where(x => x.DepartureTimeUtc >= request.DepartureFromUtc);
        }

        if (request.DepartureToUtc is not null)
        {
            q = q.Where(x => x.DepartureTimeUtc < request.DepartureToUtc);
        }

        // Chronological order; flight number and Id make the order stable for paging.
        var projectedQuery = q.OrderBy(x => x.DepartureTimeUtc)
            .ThenBy(x => x.FlightNumber)
            .ThenBy(x => x.Id)
            .Select(x => new ListFlightsQueryDto
            {
                Id = x.Id,
                FlightNumber = x.FlightNumber,
                AirlineId = x.AirlineId,
                AirlineIataCode = x.Airline!.IataCode,
                AirlineName = x.Airline!.Name,
                DepartureAirportId = x.DepartureAirportId,
                DepartureAirportIataCode = x.DepartureAirport!.IataCode,
                DepartureAirportName = x.DepartureAirport!.Name,
                DepartureCityName = x.DepartureAirport!.City!.Name,
                ArrivalAirportId = x.ArrivalAirportId,
                ArrivalAirportIataCode = x.ArrivalAirport!.IataCode,
                ArrivalAirportName = x.ArrivalAirport!.Name,
                ArrivalCityName = x.ArrivalAirport!.City!.Name,
                DepartureTimeUtc = x.DepartureTimeUtc,
                ArrivalTimeUtc = x.ArrivalTimeUtc
            });

        return await PageResult<ListFlightsQueryDto>.FromQueryableAsync(projectedQuery, request.Paging, ct);
    }
}
