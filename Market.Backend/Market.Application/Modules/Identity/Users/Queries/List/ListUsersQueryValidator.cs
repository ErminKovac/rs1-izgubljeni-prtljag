namespace Market.Application.Modules.Identity.Users.Queries.List;

public sealed class ListUsersQueryValidator : AbstractValidator<ListUsersQuery>
{
    public ListUsersQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(MarketUserEntity.Constraints.EmailMaxLength)
            .WithMessage($"Pretraga može imati najviše {MarketUserEntity.Constraints.EmailMaxLength} znakova.");

        RuleFor(x => x.Role)
            .IsInEnum().WithMessage("Nepoznata uloga.");

        RuleFor(x => x.AirportId)
            .GreaterThan(0).When(x => x.AirportId.HasValue);
    }
}
