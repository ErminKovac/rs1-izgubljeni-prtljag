using Market.Application.Modules.Identity.Users.Common;

namespace Market.Application.Modules.Identity.Users.Queries.GetById;

public sealed class GetUserByIdQueryHandler(IAppDbContext ctx)
    : IRequestHandler<GetUserByIdQuery, UserRolesDto>
{
    public async Task<UserRolesDto> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        return await ctx.Users.AsNoTracking()
                   .Where(x => x.Id == request.Id)
                   .ToRolesDto()
                   .FirstOrDefaultAsync(ct)
               ?? throw new MarketNotFoundException($"Korisnik (ID={request.Id}) nije pronađen.");
    }
}
