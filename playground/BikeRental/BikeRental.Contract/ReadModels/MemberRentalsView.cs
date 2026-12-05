using System.Collections.Immutable;

namespace BikeRental.ReadModels;

/// <summary>
/// Read model representing active bike rentals for a member.
/// </summary>
public sealed record MemberRentalsView
{
    /// <summary>
    /// Gets the unique identifier of the member.
    /// </summary>
    public MemberId MemberId { get; init; }

    /// <summary>
    /// Gets the set of bike identifiers currently rented by the member.
    /// </summary>
    public ImmutableHashSet<BikeId> RentedBikeIds { get; init; } = [];
}
