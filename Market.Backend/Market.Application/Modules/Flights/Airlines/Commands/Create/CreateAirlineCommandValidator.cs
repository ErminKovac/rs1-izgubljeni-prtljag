using Market.Application.Modules.Flights.Airlines.Common;

namespace Market.Application.Modules.Flights.Airlines.Commands.Create;

public sealed class CreateAirlineCommandValidator : AbstractValidator<CreateAirlineCommand>
{
    public CreateAirlineCommandValidator()
    {
        // Only the request itself; whether the IATA code is free is checked by the handler (409).
        this.AddAirlineFieldRules(x => x.IataCode, x => x.Name, x => x.MaxCompensationAmount, x => x.SearchPeriodDays);
    }
}
