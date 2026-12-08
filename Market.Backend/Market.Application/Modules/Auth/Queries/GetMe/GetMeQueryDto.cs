namespace Market.Application.Modules.Auth.Queries.GetMe;

public sealed class GetMeQueryDto
{
    public required int Id { get; init; }
    public required string Email { get; init; }
    public required string Firstname { get; init; }
    public required string Lastname { get; init; }
    public required string? Address { get; init; }
    public required string? City { get; init; }
    public required bool IsAdmin { get; init; }
    public required bool IsManager { get; init; }
    public required bool IsEmployee { get; init; }
    public required bool IsCourier { get; init; }

    /// <summary>Airport of an employee, e.g. "SJJ – Međunarodni aerodrom Sarajevo"; null for other users.</summary>
    public required int? AirportId { get; init; }
    public required string? AirportName { get; init; }
}
