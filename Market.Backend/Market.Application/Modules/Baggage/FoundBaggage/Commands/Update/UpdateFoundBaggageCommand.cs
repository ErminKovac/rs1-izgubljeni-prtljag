namespace Market.Application.Modules.Baggage.FoundBaggage.Commands.Update;

/// <summary>
/// Changes found baggage. Who recorded it does not change.
/// </summary>
public sealed class UpdateFoundBaggageCommand : IRequest<Unit>
{
    /// <summary>Taken from the route (PUT /FoundBaggage/{id}), not from the body.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    public required int AirportId { get; set; }

    public int? FlightId { get; set; }

    public string? TagNumber { get; set; }

    public required BaggageType BaggageType { get; set; }

    public required string Color { get; set; }

    public required string Description { get; set; }

    public required DateTime FoundAtUtc { get; set; }
}
