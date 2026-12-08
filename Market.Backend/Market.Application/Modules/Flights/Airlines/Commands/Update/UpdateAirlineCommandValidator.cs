using Market.Application.Modules.Flights.Airlines.Common;

namespace Market.Application.Modules.Flights.Airlines.Commands.Update;

public sealed class UpdateAirlineCommandValidator : AbstractValidator<UpdateAirlineCommand>
{
    public UpdateAirlineCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        this.AddAirlineFieldRules(x => x.IataCode, x => x.Name, x => x.MaxCompensationAmount, x => x.SearchPeriodDays);
    }
}
