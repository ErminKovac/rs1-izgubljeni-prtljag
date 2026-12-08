namespace Market.Application.Modules.Identity.Users.Common;

/// <summary>One user with the roles: a row of the user list and the result of GET /Users/{id}.</summary>
public sealed class UserRolesDto
{
    public required int Id { get; init; }
    public required string Firstname { get; init; }
    public required string Lastname { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }
    public required bool IsEmployee { get; init; }
    public required bool IsCourier { get; init; }
    public required int? AirportId { get; init; }
    public required string? AirportIataCode { get; init; }
    public required string? AirportName { get; init; }
    public required bool IsEnabled { get; init; }
}

internal static class UserRolesProjection
{
    /// <summary>The same projection for the list and GetById (translated to SQL).</summary>
    public static IQueryable<UserRolesDto> ToRolesDto(this IQueryable<MarketUserEntity> q) =>
        q.Select(x => new UserRolesDto
        {
            Id = x.Id,
            Firstname = x.Firstname,
            Lastname = x.Lastname,
            Email = x.Email,
            IsAdmin = x.IsAdmin,
            IsEmployee = x.IsEmployee,
            IsCourier = x.IsCourier,
            AirportId = x.AirportId,
            AirportIataCode = x.Airport != null ? x.Airport.IataCode : null,
            AirportName = x.Airport != null ? x.Airport.Name : null,
            IsEnabled = x.IsEnabled
        });
}
