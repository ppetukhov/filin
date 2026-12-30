using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental;

[Decider]
sealed class AddBikeToFleetDecider : IDecider<AddBikeToFleet, BikeState>
{
    public static DecideResult Decide(AddBikeToFleet command) => ToEvent(command, BikeStatus.Unknown);

    public static DecideResult Decide(AddBikeToFleet command, BikeState state) =>
        ToEvent(command, state.Statuses.GetValueOrDefault(command.BikeId, BikeStatus.Unknown));

    static DecideResult ToEvent(AddBikeToFleet command, BikeStatus status) =>
        status == BikeStatus.Unknown
            ? new V1.BikeAddedToFleet(command.BikeId).ToDcbEvent(command)
            : DomainErrors.Bike.AlreadyInFleet(command.BikeId);
}

[Decider]
sealed class SendBikeToRepairDecider : IDecider<SendBikeToRepair, BikeState>
{
    public static DecideResult Decide(SendBikeToRepair command) =>
        DomainErrors.Bike.NotAvailable(command.BikeId);

    public static DecideResult Decide(SendBikeToRepair command, BikeState state)
    {
        if (state.Statuses.GetValueOrDefault(command.BikeId, BikeStatus.Unknown) != BikeStatus.Available)
        {
            return DomainErrors.Bike.NotAvailable(command.BikeId);
        }

        return new V1.BikeSentToRepair(command.BikeId).ToDcbEvent([]);
    }
}

[Decider]
sealed class RepairBikeDecider : IDecider<RepairBike, BikeState>
{
    public static DecideResult Decide(RepairBike command) =>
        DomainErrors.Bike.NotInRepair(command.BikeId);

    public static DecideResult Decide(RepairBike command, BikeState state)
    {
        if (state.Statuses.GetValueOrDefault(command.BikeId, BikeStatus.Unknown) != BikeStatus.InRepair)
        {
            return DomainErrors.Bike.NotInRepair(command.BikeId);
        }

        return new V1.BikeRepaired(command.BikeId).ToDcbEvent(command);
    }
}

[Decider]
sealed class RentBikeDecider : IDecider<RentBike, RentalState>
{
    public static DecideResult Decide(RentBike command) =>
        DomainErrors.Bike.NotAvailable(command.BikeId);

    public static DecideResult Decide(RentBike command, RentalState state)
    {
        if (state.Statuses.GetValueOrDefault(command.BikeId, BikeStatus.Unknown) != BikeStatus.Available)
        {
            return DomainErrors.Bike.NotAvailable(command.BikeId);
        }

        if (state.ActiveRentals.GetValueOrDefault(command.MemberId) >= 2)
        {
            return DomainErrors.Member.LimitReached(command.MemberId);
        }

        return new V1.BikeRented(command.BikeId, command.MemberId).ToDcbEvent(command);
    }
}

[Decider]
sealed class ReturnBikeDecider : IDecider<ReturnBike, RentalState>
{
    public static DecideResult Decide(ReturnBike command) =>
        DomainErrors.Bike.NotRented(command.BikeId);

    public static DecideResult Decide(ReturnBike command, RentalState state)
    {
        if (state.Statuses.GetValueOrDefault(command.BikeId, BikeStatus.Unknown) != BikeStatus.Rented)
        {
            return DomainErrors.Bike.NotRented(command.BikeId);
        }

        if (!state.Borrowers.TryGetValue(command.BikeId, out var borrowerId) ||
            borrowerId != command.MemberId)
        {
            return DomainErrors.Bike.RentedByAnotherMember(command.BikeId);
        }

        var returned = new V1.BikeReturned(command.BikeId, command.MemberId).ToDcbEvent(command);

        if (!command.Damaged)
        {
            return returned;
        }

        var sentToRepair = new V1.BikeSentToRepair(command.BikeId).ToDcbEvent([]);
        return (returned, sentToRepair);
    }
}
