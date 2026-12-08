using System.Text.Json.Serialization;

namespace Market.Application.Modules.Identity.Users.Commands.UpdateRoles;

/// <summary>The administrator assigns roles to a user (issue #5). No role = passenger.</summary>
public sealed class UpdateUserRolesCommand : IRequest<Unit>
{
    /// <summary>Taken from the route (PUT /Users/{id}/roles), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public bool IsAdmin { get; set; }
    public bool IsEmployee { get; set; }
    public bool IsCourier { get; set; }

    /// <summary>Required for an employee (the airport where they work); must be empty otherwise.</summary>
    public int? AirportId { get; set; }
}
