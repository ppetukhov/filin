# Bike Rental

[English](BikeRental.md) | [Русский](../../ru/examples/BikeRental.md)

Based on [dcb.events/examples/bike-rental](https://dcb.events/examples/bike-rental/). Sample: [`samples/BikeRental`](../../../samples/BikeRental/README.md).

## Challenge

- A bike can be rented only while it is available, not while rented or in repair.
- A member can rent at most two bikes at a time and can return only bikes they rented.
- A bike returned damaged goes to repair in the same decision.

The core problem is enforcing bike availability, per-member rental limits, and atomic damaged returns across bikes and members without locking unrelated data.

## Traditional approaches

- **Separate `Bike` and `Member` aggregates:** each aggregate stays small, but rental limits and return ownership span both entities; read-model checks and compensating sagas provide only eventual consistency and can revoke a rental after confirmation.
- **Larger aggregate (for example `Fleet`):** grouping bikes and members into one aggregate restores strong consistency, but every command locks the whole fleet and creates contention.
- **Reservation pattern:** reserve the bike and a member slot before confirming the rental and release them on failure; this adds extra state, latency, and cleanup for abandoned reservations.

## DCB model

Events: `BikeAddedToFleet`, `BikeRented`, `BikeReturned`, `BikeSentToRepair`, `BikeRepaired`.

Commands: `AddBikeToFleet`, `SendBikeToRepair`, `RepairBike`, `RentBike`, `ReturnBike`.

Projections:

- bike `status`: `Unknown` → `Available` → `Rented` / `InRepair`;
- member `activeRentals`: incremented by `BikeRented`, decremented by `BikeReturned`;
- `BikeRentedByMember(bike, member)` for return ownership.

`RentBike` and `ReturnBike` carry both `bike` and `member` tags, so concurrent rentals by the same member or on the same bike share a consistency boundary.

## Filin implementation

`BikeStatus` is an enum. `BikeStateProjector` handles bike lifecycle commands; `RentalStateProjector` projects bike events and member rentals into maps keyed by bike and member ids, so deciders look up only the command's entities. A damaged `ReturnBike` returns two events and appends them atomically.

## Scenarios

The tests cover renting available, rented, repaired, and third bikes; sending rented bikes to repair; returning rented, foreign, and damaged bikes; and renting again after a return.

Run:

```bash
dotnet test samples/BikeRental/BikeRental.slnx -c Release
```
