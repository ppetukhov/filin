using BikeRental.ReadModels;
using BikeRental.UseCases;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Deciders;

[Decider]
sealed class SendBikeToRepairDecider : IDecider<SendBikeToRepair, BikeStatusState>
{
    public static DecideResult Decide(SendBikeToRepair command) =>
        DomainErrors.Bike.NotAvailable(command.BikeId);

    public static DecideResult Decide(SendBikeToRepair command, BikeStatusState state) =>
        state.Status != BikeStatus.Available
            ? DomainErrors.Bike.NotAvailable(command.BikeId)
            : ToEvent(command);

    static DcbEvent ToEvent(SendBikeToRepair command) =>
        new V1.BikeSentToRepair(command.BikeId).ToDcbEvent(command);
}
