# Bike Rental — Dynamic Consistency Boundaries (DCB) with Filin

[English](BikeRental.md) | [Русский](../../ru/examples/BikeRental.md)

This repository contains a complete, production-ready implementation of the **Bike Rental** example based on the specification from [dcb.events/examples/bike-rental/](https://dcb.events/examples/bike-rental/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In a bike rental system, business domain rules often span multiple domain concepts simultaneously:

1. **Bike Lifecycle**: A bike transitions through operational states (`Available` → `Rented` → `InRepair` → `Available`).
2. **Per-Member Rental Limits**: A member can have at most **2 active rentals** at any point in time.
3. **Rental Ownership Verification**: A bike can only be returned by the specific member who rented it.
4. **Damaged Returns**: Returning a damaged bike must atomically transition its state to `InRepair` without leaving any transient window of availability.

### The Core Problem in Event Sourcing & DDD:

How do you enforce strong consistency across multiple entities (e.g., verifying `Bike` availability AND `Member` rental count during `RentBike`) without:
- Creating a single massive aggregate root that causes high database lock contention?
- Introducing race conditions where a member concurrently rents more than the permitted limit?
- Relying on eventual consistency and complex compensation logic for critical business invariants?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle multi-entity invariants through one of three trade-offs:

### 1. Monolithic Aggregate Root (e.g., `Fleet` Aggregate)

- **Mechanism**: Group all bikes and members into a single `FleetAggregate`.
- **Drawback**: Every command (`RentBike`, `ReturnBike`, `AddBike`) locks the entire fleet. Under concurrent requests, optimistic concurrency exceptions skyrocket, severely degrading performance and throughput.

### 2. Sagas / Process Managers with Eventual Consistency

- **Mechanism**: Execute commands against individual `Bike` and `Member` aggregates independently. If a rule is violated asynchronously (e.g. member exceeded 2 rentals due to concurrent requests), issue compensating actions (e.g. automatically cancel/unrent).
- **Drawback**: High operational complexity, poor user experience (a user is told "rental confirmed" only to have it revoked seconds later), and potential real-world state conflicts (e.g., a physical lock opens when it shouldn't).

### 3. Database-Level Relational Locks / Out-of-Band Queries

- **Mechanism**: Query relational read tables with SQL pessimistic locks (`SELECT FOR UPDATE`) before emitting events.
- **Drawback**: Breaks Event Sourcing principles, couples decision logic to database storage implementations, and bypasses aggregate boundary isolation guarantees.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed, static aggregate roots, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries

Commands declare affected domain tags via attributes:
```csharp
public sealed partial record RentBike(
    [EventTag("bike")] BikeId BikeId,
    [EventTag("member")] MemberId MemberId) : ICommand<RentBikeState>;
```
When `RentBike` is executed, Filin dynamically forms a consistency boundary containing events tagged with `bike:{bikeId}` **AND** `member:{memberId}`. This guarantees strong consistency across both entities during command evaluation without locking unrelated bikes or members.

#### 2. Specialized Decision States & Deciders

Instead of loading full aggregate state into memory, `RentBikeStateProjector` projects only the events matching the dynamic tags into a lightweight decision state (`RentBikeState`):
```csharp
public sealed record RentBikeState
{
    public BikeStatus Status { get; init; } = BikeStatus.Unknown;
    public int ActiveRentalsCount { get; init; }
}
```
The decider validates all invariants deterministically:
```csharp
public static DecideResult Decide(RentBike command, RentBikeState state)
{
    if (state.Status != BikeStatus.Available)
        return DomainErrors.Bike.NotAvailable(command.BikeId);

    if (state.ActiveRentalsCount >= MaxActiveRentals)
        return DomainErrors.Member.LimitReached(command.MemberId, MaxActiveRentals);

    return ToEvent(command);
}
```

#### 3. Atomic Multi-Event Emission (Damaged Returns)

When a bike is returned damaged, `ReturnBikeDecider` atomically emits two events in a single transaction:
```csharp
var bikeReturnedEvent = new V1.BikeReturned(command.BikeId, command.MemberId).ToDcbEvent(command);
var bikeSentToRepairEvent = new V1.BikeSentToRepair(command.BikeId).ToDcbEvent(command);
return (bikeReturnedEvent, bikeSentToRepairEvent);
```

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses.

---

## 🌐 REST API Endpoints Overview

- `POST /bike-rental/bikes` — Add a bike (`201 Created`)
- `GET /bike-rental/bikes/{bikeId}` — Get bike status (`200 OK`)
- `POST /bike-rental/bikes/{bikeId}/rent` — Rent a bike (`201 Created`)
- `POST /bike-rental/bikes/{bikeId}/return` — Return a bike (`200 OK`)
- `POST /bike-rental/bikes/{bikeId}/send-to-repair` — Send bike to repair (`200 OK`)
- `POST /bike-rental/bikes/{bikeId}/repair` — Complete bike repair (`200 OK`)
- `GET /bike-rental/members/{memberId}/rentals` — Get active rentals for a member (`200 OK`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** resolves the classic trade-off between consistency and concurrency in Event-Sourced architectures:

1. **High Concurrency**: Unrelated bikes and members execute completely in parallel without lock contention.
2. **Strong Invariant Guarantees**: Multi-entity rules (such as per-member rental limits and return ownership) are guaranteed strongly consistent within their dynamic boundary.
3. **Clean Domain Logic**: Deciders and projectors remain pure, side-effect-free, and highly testable functions.
4. **Declarative Boundaries**: Boundaries are configured declaratively using attributes (`[EventTag]`, `[QueryTagParameters]`), eliminating boilerplate storage locking code.
