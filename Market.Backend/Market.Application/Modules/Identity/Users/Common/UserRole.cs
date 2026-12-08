namespace Market.Application.Modules.Identity.Users.Common;

/// <summary>
/// Role filter on the user list (issue #5). The roles are stored as flags on the user (IsAdmin, IsEmployee, IsCourier);
/// a user without any of them is a passenger.
/// </summary>
public enum UserRole
{
    Passenger = 1,
    Employee = 2,
    Courier = 3,
    Admin = 4
}
