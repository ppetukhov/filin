using Filin;

namespace BikeRental;

public sealed partial record AddBikeToFleet(
    [EventTag("bike")] string BikeId) : ICommand<BikeState>;

public sealed partial record SendBikeToRepair(
    [EventTag("bike")] string BikeId) : ICommand<BikeState>;

public sealed partial record RepairBike(
    [EventTag("bike")] string BikeId) : ICommand<BikeState>;

public sealed partial record RentBike(
    [EventTag("bike")] string BikeId,
    [EventTag("member")] string MemberId) : ICommand<RentalState>;

public sealed partial record ReturnBike(
    [EventTag("bike")] string BikeId,
    [EventTag("member")] string MemberId,
    bool Damaged) : ICommand<RentalState>;
