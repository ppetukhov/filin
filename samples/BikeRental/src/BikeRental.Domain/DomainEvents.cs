using Filin;

namespace BikeRental;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("BikeAddedToFleet")]
        public sealed record BikeAddedToFleet([EventTag("bike")] string BikeId);

        [EventType("BikeRented")]
        public sealed record BikeRented(
            [EventTag("bike")] string BikeId,
            [EventTag("member")] string MemberId);

        [EventType("BikeReturned")]
        public sealed record BikeReturned(
            [EventTag("bike")] string BikeId,
            [EventTag("member")] string MemberId);

        [EventType("BikeSentToRepair")]
        public sealed record BikeSentToRepair([EventTag("bike")] string BikeId);

        [EventType("BikeRepaired")]
        public sealed record BikeRepaired([EventTag("bike")] string BikeId);
    }
}
