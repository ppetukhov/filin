using BikeRental.ReadModels;

using Filin;

namespace BikeRental.UseCases;

/// <summary>
/// Represents a query to retrieve active rentals for a member.
/// </summary>
/// <param name="MemberId">The unique identifier of the target member.</param>
public sealed partial record GetMemberRentals([EventTag("member")] MemberId MemberId) : IQuery<MemberRentalsView>;
