using Filin;

namespace BikeRental;

/// <summary>
/// Centralized factory for all domain and business errors.
/// </summary>
public static class DomainErrors
{
    internal static class Bike
    {
        internal static DecideResult AlreadyInFleet(BikeId bikeId) =>
            ("BIKE_ALREADY_IN_FLEET", $"Bike '{bikeId}' is already part of the fleet.");

        internal static DecideResult NotAvailable(BikeId bikeId) =>
            ("BIKE_NOT_AVAILABLE", $"Bike '{bikeId}' is not available for rental or repair.");

        internal static DecideResult NotInRepair(BikeId bikeId) =>
            ("BIKE_NOT_IN_REPAIR", $"Bike '{bikeId}' is not currently in repair.");

        internal static DecideResult NotRented(BikeId bikeId) =>
            ("BIKE_NOT_RENTED", $"Bike '{bikeId}' is not currently rented.");

        internal static DecideResult RentedByAnotherMember(BikeId bikeId, MemberId memberId) =>
            ("BIKE_RENTED_BY_ANOTHER_MEMBER", $"Bike '{bikeId}' was not rented by member '{memberId}'.");
    }

    internal static class Member
    {
        internal static DecideResult LimitReached(MemberId memberId, int maxLimit = 2) =>
            ("MEMBER_RENTAL_LIMIT_REACHED", $"Member '{memberId}' has reached the maximum active rental limit of {maxLimit} bikes.");
    }
}
