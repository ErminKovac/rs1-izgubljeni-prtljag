namespace Market.Application.Modules.Baggage.FoundBaggage.Queries.GetById;

public sealed class GetFoundBaggageByIdQueryValidator : AbstractValidator<GetFoundBaggageByIdQuery>
{
    public GetFoundBaggageByIdQueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Id mora biti pozitivan broj.");
    }
}
