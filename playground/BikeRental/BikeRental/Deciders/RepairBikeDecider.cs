using BikeRental.ReadModels;
using BikeRental.UseCases;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Deciders;

[Decider]
sealed class RepairBikeDecider : IDecider<RepairBike, BikeStatusState>
{
    public static DecideResult Decide(RepairBike command) =>
        DomainErrors.Bike.NotInRepair(command.BikeId);

    public static DecideResult Decide(RepairBike command, BikeStatusState state) =>
        state.Status != BikeStatus.InRepair
            ? DomainErrors.Bike.NotInRepair(command.BikeId)
            : ToEvent(command);

    static DcbEvent ToEvent(RepairBike command) =>
        new V1.BikeRepaired(command.BikeId).ToDcbEvent(command);
}
