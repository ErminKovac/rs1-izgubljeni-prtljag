namespace Market.Application.Modules.Flights.Airlines.Queries.GetById;

public sealed class GetAirlineByIdQueryValidator : AbstractValidator<GetAirlineByIdQuery>
{
    public GetAirlineByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan broj.");
    }
}
