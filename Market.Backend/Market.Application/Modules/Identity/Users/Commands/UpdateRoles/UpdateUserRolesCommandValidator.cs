namespace Market.Application.Modules.Identity.Users.Commands.UpdateRoles;

public sealed class UpdateUserRolesCommandValidator : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        // The same rules as the check constraints on the Users table.
        RuleFor(x => x.IsCourier)
            .Equal(false).When(x => x.IsEmployee)
            .WithMessage("Korisnik ne može biti i službenik i kurir.");

        // Two separate rules: in FluentValidation a When(...) at the end of a chain applies to EVERY rule before it
        // in that chain, so "required for an employee" and "empty otherwise" cannot be one chain.
        When(x => x.IsEmployee, () =>
        {
            RuleFor(x => x.AirportId)
                .NotNull().WithMessage("Službenik mora imati aerodrom na kojem radi.")
                .GreaterThan(0).WithMessage("Službenik mora imati aerodrom na kojem radi.");
        });

        When(x => !x.IsEmployee, () =>
        {
            RuleFor(x => x.AirportId)
                .Null().WithMessage("Aerodrom se bira samo za službenika.");
        });
    }
}
