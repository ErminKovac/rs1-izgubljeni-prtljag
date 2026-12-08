using System.Text.Json.Serialization;

namespace Market.Application.Modules.Flights.Airlines.Commands.Update;

public sealed class UpdateAirlineCommand : IRequest<Unit>
{
    /// <summary>Taken from the route (PUT /Airlines/{id}), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public required string IataCode { get; set; }
    public required string Name { get; set; }
    public required decimal MaxCompensationAmount { get; set; }
    public required int SearchPeriodDays { get; set; }
}
