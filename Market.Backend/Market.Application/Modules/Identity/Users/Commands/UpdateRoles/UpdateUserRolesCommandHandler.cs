namespace Market.Application.Modules.Identity.Users.Commands.UpdateRoles;

public sealed class UpdateUserRolesCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<UpdateUserRolesCommand, Unit>
{
    public async Task<Unit> Handle(UpdateUserRolesCommand request, CancellationToken ct)
    {
        // An administrator could remove their own admin role and lock everyone out of the admin pages.
        if (request.Id == currentUser.UserId)
            throw new MarketBusinessRuleException("user.ownRoles",
                "Ne možete mijenjati vlastite uloge. To može uraditi drugi administrator.");

        var user = await ctx.Users.FirstOrDefaultAsync(x => x.Id == request.Id, ct)
                   ?? throw new MarketNotFoundException($"Korisnik (ID={request.Id}) nije pronađen.");

        if (request.AirportId is int airportId && !await ctx.Airports.AnyAsync(x => x.Id == airportId, ct))
            throw new MarketNotFoundException($"Aerodrom (ID={airportId}) nije pronađen.");

        var changed = user.IsAdmin != request.IsAdmin
                      || user.IsEmployee != request.IsEmployee
                      || user.IsCourier != request.IsCourier
                      || user.AirportId != request.AirportId;

        if (!changed)
            return Unit.Value;

        user.IsAdmin = request.IsAdmin;
        user.IsEmployee = request.IsEmployee;
        user.IsCourier = request.IsCourier;
        user.AirportId = request.AirportId;

        // The roles are claims in the access token. Raising TokenVersion makes the user's current tokens invalid
        // (see ValidateUserAndTokenVersionAsync), so the user logs in again and gets a token with the new roles.
        // Without this, a removed role would still work until the token expires.
        user.TokenVersion++;

        await ctx.SaveChangesAsync(ct);

        return Unit.Value;
    }
}
