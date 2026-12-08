using Market.Application.Modules.Identity.Users.Common;

namespace Market.Application.Modules.Identity.Users.Queries.GetById;

public sealed class GetUserByIdQuery : IRequest<UserRolesDto>
{
    public int Id { get; set; }
}
