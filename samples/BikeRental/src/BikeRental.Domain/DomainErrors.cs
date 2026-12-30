using Filin;

namespace BikeRental;

static class DomainErrors
{
    internal static class Bike
    {
        internal static DecideResult AlreadyInFleet(string bikeId) =>
            ("BIKE_ALREADY_IN_FLEET", $"Bike '{bikeId}' is already part of the fleet.");

        internal static DecideResult NotAvailable(string bikeId) =>
            ("BIKE_NOT_AVAILABLE", $"Bike '{bikeId}' is not available.");

        internal static DecideResult NotInRepair(string bikeId) =>
            ("BIKE_NOT_IN_REPAIR", $"Bike '{bikeId}' is not in repair.");

        internal static DecideResult NotRented(string bikeId) =>
            ("BIKE_NOT_RENTED", $"Bike '{bikeId}' is not rented.");

        internal static DecideResult RentedByAnotherMember(string bikeId) =>
            ("BIKE_RENTED_BY_ANOTHER_MEMBER", $"Bike '{bikeId}' is rented by another member.");
    }

    internal static class Member
    {
        internal static DecideResult LimitReached(string memberId) =>
            ("MEMBER_RENTAL_LIMIT_REACHED", $"Member '{memberId}' already rents two bikes.");
    }
}
