using Filin;

namespace BikeRental;

/// <summary>
/// Domain events for the Bike Rental domain.
/// </summary>
static partial class DomainEvents
{
    internal static partial class V1
    {
        /// <summary>
        /// Emitted when a new bike is added to the fleet.
        /// </summary>
        [EventType("BikeAddedToFleet")]
        public sealed record BikeAddedToFleet(
            [EventTag("bike")] BikeId BikeId);

        /// <summary>
        /// Emitted when an available bike is rented by a member.
        /// </summary>
        [EventType("BikeRented")]
        public sealed record BikeRented(
            [EventTag("bike")] BikeId BikeId,
            [EventTag("member")] MemberId MemberId);

        /// <summary>
        /// Emitted when a rented bike is returned by a member.
        /// </summary>
        [EventType("BikeReturned")]
        public sealed record BikeReturned(
            [EventTag("bike")] BikeId BikeId,
            [EventTag("member")] MemberId MemberId);

        /// <summary>
        /// Emitted when a bike is sent to repair service.
        /// </summary>
        [EventType("BikeSentToRepair")]
        public sealed record BikeSentToRepair(
            [EventTag("bike")] BikeId BikeId);

        /// <summary>
        /// Emitted when repair work on a bike is completed.
        /// </summary>
        [EventType("BikeRepaired")]
        public sealed record BikeRepaired(
            [EventTag("bike")] BikeId BikeId);
    }
}
