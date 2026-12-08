namespace Market.Shared.Constants;

/// <summary>
/// Names of the authorization policies registered in Market.API (see <c>AddAuthorization</c>).
/// Use them with <c>[Authorize(Policy = PolicyNames.Admin)]</c> instead of repeating string literals.
/// </summary>
public static class PolicyNames
{
    /// <summary>
    /// Only users whose access token contains the claim <c>is_admin = "true"</c>.
    /// </summary>
    public const string Admin = "Admin";

    /// <summary>
    /// Airport staff: users with <c>is_employee = "true"</c> (airport employee) or <c>is_admin = "true"</c>.
    /// Used for work such as recording found baggage (#8).
    /// </summary>
    public const string Staff = "Staff";

    /// <summary>
    /// Couriers (<c>is_courier = "true"</c>) or administrators: baggage delivery (#13). Issue #5.
    /// </summary>
    public const string Courier = "Courier";
}
