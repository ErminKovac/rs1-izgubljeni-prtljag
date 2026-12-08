using Market.Application.Modules.Baggage.FoundBaggage.Common;

namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Create;

public sealed class CreateFoundBaggageCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<CreateFoundBaggageCommand, int>
{
    public async Task<int> Handle(CreateFoundBaggageCommand request, CancellationToken ct)
    {
        // The policy on the controller lets only logged-in staff through, so the id is always there.
        var userId = currentUser.UserId
            ?? throw new MarketUnauthorizedException("Korisnik nije prijavljen.");

        await FoundBaggageRules.EnsureValidAsync(ctx, request.AirportId, request.FlightId, ct);

        var baggage = new FoundBaggageEntity
        {
            AirportId = request.AirportId,
            FlightId = request.FlightId,
            RecordedById = userId,
            TagNumber = FoundBaggageEntity.NormalizeTagNumber(request.TagNumber),
            BaggageType = request.BaggageType,
            Color = request.Color.Trim(),
            Description = request.Description.Trim(),
            FoundAtUtc = request.FoundAtUtc
        };

        ctx.FoundBaggage.Add(baggage);
        await ctx.SaveChangesAsync(ct);

        return baggage.Id;
    }
}
