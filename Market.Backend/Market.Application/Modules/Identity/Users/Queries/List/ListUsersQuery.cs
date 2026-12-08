using Market.Application.Modules.Identity.Users.Common;

namespace Market.Application.Modules.Identity.Users.Queries.List;

/// <summary>Users with their roles, for the administrator (issue #5).</summary>
public sealed class ListUsersQuery : BasePagedQuery<UserRolesDto>
{
    /// <summary>Search by first name, last name or email (contains, case-insensitive). (optional)</summary>
    public string? Search { get; init; }

    /// <summary>Only users with this role (passenger = no role). (optional)</summary>
    public UserRole? Role { get; init; }

    /// <summary>Only employees of this airport. (optional)</summary>
    public int? AirportId { get; init; }
}
