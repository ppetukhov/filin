using BikeRental.ReadModels;
using BikeRental.UseCases;

using Filin;

using static BikeRental.DomainEvents;

namespace BikeRental.Deciders;

[Decider]
sealed class AddBikeToFleetDecider : IDecider<AddBikeToFleet, BikeStatusState>
{
    public static DecideResult Decide(AddBikeToFleet command) => ToEvent(command);

    public static DecideResult Decide(AddBikeToFleet command, BikeStatusState state) =>
        state.Status != BikeStatus.Unknown
            ? DomainErrors.Bike.AlreadyInFleet(command.BikeId)
            : ToEvent(command);

    static DcbEvent ToEvent(AddBikeToFleet command) =>
        new V1.BikeAddedToFleet(command.BikeId).ToDcbEvent(command);
}
