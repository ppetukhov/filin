using System.Collections.Immutable;

namespace BikeRental;

public enum BikeStatus
{
    Unknown,
    Available,
    Rented,
    InRepair
}

public sealed record BikeState
{
    public ImmutableDictionary<string, BikeStatus> Statuses { get; init; } = [];
}

public sealed record RentalState
{
    public ImmutableDictionary<string, BikeStatus> Statuses { get; init; } = [];

    public ImmutableDictionary<string, string> Borrowers { get; init; } = [];

    public ImmutableDictionary<string, int> ActiveRentals { get; init; } = [];
}
