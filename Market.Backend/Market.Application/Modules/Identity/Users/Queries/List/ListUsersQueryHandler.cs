using Market.Application.Modules.Identity.Users.Common;

namespace Market.Application.Modules.Identity.Users.Queries.List;

public sealed class ListUsersQueryHandler(IAppDbContext ctx)
    : IRequestHandler<ListUsersQuery, PageResult<UserRolesDto>>
{
    public async Task<PageResult<UserRolesDto>> Handle(ListUsersQuery request, CancellationToken ct)
    {
        var q = ctx.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim().ToLower();
            q = q.Where(x => x.Firstname.ToLower().Contains(term)
                || x.Lastname.ToLower().Contains(term)
                || x.Email.ToLower().Contains(term));
        }

        q = request.Role switch
        {
            UserRole.Admin => q.Where(x => x.IsAdmin),
            UserRole.Employee => q.Where(x => x.IsEmployee),
            UserRole.Courier => q.Where(x => x.IsCourier),
            // a passenger has none of the three roles (IsManager is a starter role the system does not use)
            UserRole.Passenger => q.Where(x => !x.IsAdmin && !x.IsEmployee && !x.IsCourier),
            _ => q
        };

        if (request.AirportId is int airportId)
            q = q.Where(x => x.AirportId == airportId);

        var projected = q
            .OrderBy(x => x.Lastname)
            .ThenBy(x => x.Firstname)
            .ThenBy(x => x.Id)
            .ToRolesDto();

        return await PageResult<UserRolesDto>.FromQueryableAsync(projected, request.Paging, ct);
    }
}
