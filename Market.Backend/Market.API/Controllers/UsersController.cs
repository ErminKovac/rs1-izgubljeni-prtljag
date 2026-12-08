using Market.Application.Modules.Identity.Users.Commands.UpdateRoles;
using Market.Application.Modules.Identity.Users.Common;
using Market.Application.Modules.Identity.Users.Queries.GetById;
using Market.Application.Modules.Identity.Users.Queries.List;
using Market.Shared.Constants;

namespace Market.API.Controllers;

/// <summary>
/// Users and their roles (issue #5). Only the administrator.
/// A user registers as a passenger; the administrator makes them an airport employee, a courier or an administrator.
/// </summary>
[ApiController]
[Route("[controller]")]
[Authorize(Policy = PolicyNames.Admin)]
public class UsersController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<PageResult<UserRolesDto>> List([FromQuery] ListUsersQuery query, CancellationToken ct)
    {
        return await sender.Send(query, ct);
    }

    [HttpGet("{id:int}")]
    public async Task<UserRolesDto> GetById(int id, CancellationToken ct)
    {
        return await sender.Send(new GetUserByIdQuery { Id = id }, ct); // NotFoundException -> 404
    }

    [HttpPut("{id:int}/roles")]
    public async Task UpdateRoles(int id, UpdateUserRolesCommand command, CancellationToken ct)
    {
        // ID from the route takes precedence
        command.Id = id;
        await sender.Send(command, ct);
        // no return -> 204 No Content
    }
}
