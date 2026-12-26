# Prevent Record Duplication — Dynamic Consistency Boundaries (DCB) with Filin

[English](PreventRecordDuplication.md) | [Русский](../../ru/examples/PreventRecordDuplication.md)

This repository contains a complete, production-ready implementation of the **Prevent Record Duplication** example based on the specification from [dcb.events/examples/prevent-record-duplication/](https://dcb.events/examples/prevent-record-duplication/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In distributed systems and web APIs handling financial or state-changing operations, guaranteeing **idempotency** is essential. Network timeouts, client retries, or interrupted background processing can easily cause duplicate request submissions. Without backend safeguards, duplicate executions create inconsistent state, duplicate billing, or corrupted records.

### Key Difficulties in Idempotency Enforcement:

1. **Frontend Resubmissions**: Client-side form disabling prevents accidental double-clicks but is not waterproof and cannot protect raw HTTP APIs or automated retries.
2. **Entity Identifier Security**: Allowing clients to generate primary domain entity IDs (such as order UUIDs) exposes domain identity creation to external callers, raising security and coupling risks.
3. **Infrastructure Complexity**: Managing temporary idempotency tokens in external stores (like Redis or relational tables) introduces operational overhead, stale token accumulation, and background TTL cleanup jobs.
4. **Reaction Idempotency**: Asynchronous event handlers that react to domain events by emitting new events (e.g. initiating payment after an order is placed) must handle process crashes and retries safely without producing duplicate reaction events.

### The Core Problem in Event Sourcing & DDD:

How do you enforce backend idempotency for both client commands and background event-handler reactions without:
- Exposing domain entity identifiers to external client callers?
- Introducing dedicated token databases or Redis caches with background TTL cleanup jobs?
- Polluting long-term domain aggregate history with temporary technical verification metadata?

---

## 🏛 Traditional Approaches

Historically, software architectures handle backend idempotency and duplicate prevention through one of three common trade-offs:

### 1. Client-Generated Entity Identifiers (UUIDs)

- **Mechanism**: The client generates a unique entity ID (such as a UUID for an `Order`) and submits it to the backend. The backend checks if an event stream with that ID already exists.
- **Drawback**: Gives the client control over internal domain entity identifiers. It couples domain identity generation to external callers and creates security risks if malicious clients probe or guess entity IDs.

### 2. Pre-Issued Server-Side Tokens / Redis with TTL

- **Mechanism**: The server generates and stores a temporary token before rendering a form or processing a request. Upon request submission, the token is verified and invalidated (or deleted) in a key-value cache (e.g., Redis).
- **Drawback**: Adds significant infrastructure overhead and operational complexity. Requires maintaining high-availability external cache clusters and scheduled background cleanup jobs to prune millions of unused or expired tokens.

### 3. Database-Level Unique Constraints & Relational Locks

- **Mechanism**: Create relational tables with SQL unique indexes on idempotency token columns, performing `SELECT FOR UPDATE` or `INSERT` pre-checks before appending domain events.
- **Drawback**: Breaks Event Sourcing isolation guarantees, couples decision logic to relational database storage engines, and introduces high database lock contention under concurrent traffic.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library resolves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed aggregate roots or external token stores, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries

Commands and events declare affected domain tags via attributes:
```csharp
public sealed partial record PlaceOrder(
    OrderId OrderId,
    [EventTag("idempotencyToken")] IdempotencyToken IdempotencyToken,
    string CustomerName) : ICommand<OrderPlacementState>;
```
When `PlaceOrder` is executed, Filin dynamically forms a consistency boundary containing events tagged with `idempotencyToken:{token}`. This guarantees that token uniqueness is verified deterministically within a lightweight, focused event boundary without locking unrelated orders.

#### 2. Specialized Decision States & Deciders

Instead of loading entire customer order histories, `OrderPlacementStateProjector` projects events matching the `idempotencyToken` tag into a lightweight decision state (`OrderPlacementState`):
```csharp
public sealed record OrderPlacementState
{
    public bool IsTokenUsed { get; init; }
}
```
The decider validates idempotency rules deterministically before emitting domain events:
```csharp
[Decider]
public sealed class PlaceOrderDecider : IDecider<PlaceOrder, OrderPlacementState>
{
    public static DecideResult Decide(PlaceOrder command) =>
        new V1.OrderPlaced(command.OrderId, command.IdempotencyToken, command.CustomerName).ToDcbEvent(command);

    public static DecideResult Decide(PlaceOrder command, OrderPlacementState state) =>
        state.IsTokenUsed
            ? DomainErrors.Order.AlreadyPlaced(command.IdempotencyToken)
            : new V1.OrderPlaced(command.OrderId, command.IdempotencyToken, command.CustomerName).ToDcbEvent(command);
}
```

#### 3. Reaction Idempotency (Events Caused by Other Events)

Idempotency tokens do not have to come from client requests. When an asynchronous event handler reacts to a domain event by appending new events (e.g., a payment handler reacting to `OrderPlaced`), an unexpected crash before saving progress could cause the handler to re-process the same event upon restart.

To prevent duplicate reaction events:
- **Derived Reaction Tokens**: The event handler derives a deterministic token from its own name and the **Sequence Position** of the triggering event:
  ```csharp
  var reactionToken = new IdempotencyToken($"reaction:{handlerName}:{sequencePosition}");
  ```
- **Handler Isolation**: Including the handler name in the token ensures multiple distinct event handlers reacting to the same triggering event do not block each other.
- **Order of Execution**: Token uniqueness is verified *before* evaluating domain constraints, ensuring that re-processing an event after a crash safely skips duplicate execution without triggering false domain rule violations.

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses:
```csharp
public static class DomainErrors
{
    public static class Order
    {
        public static DecideResult AlreadyPlaced(IdempotencyToken idempotencyToken) =>
            ("IDEMPOTENCY_TOKEN_ALREADY_USED", $"Order was already placed with idempotency token '{idempotencyToken}'.");
    }
}
```

#### 6. In-Memory Projections

`OrderPlacementStateProjector` (0 or 1 `pOrderPlaced` event per idempotency token) and `OrderViewProjector` (a single `pOrderPlaced` event per order) are marked `InMemoryOnly = true`. Replaying these small event sets is cheaper than projection store round-trips; the aggregate orders list stays persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /prevent-record-duplication/orders` — Retrieve all placed orders (`200 OK`)
- `POST /prevent-record-duplication/orders` — Place an order with client-generated idempotency token (`201 CreatedAtRoute`)
- `GET /prevent-record-duplication/orders/{orderId}` — Retrieve order details by OrderId (`200 OK` or `404 Not Found`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** demonstrates how Dynamic Consistency Boundaries can enforce technical non-domain constraints (such as idempotency and duplicate request prevention) cleanly alongside core business rules:

1. **Enforcement of Non-Domain Constraints**: DCB seamlessly handles technical infrastructure requirements (token uniqueness and reaction idempotency) without cluttering domain aggregates.
2. **Accidental Resubmission vs. Fraudulent Manipulation**: This pattern is specifically designed to prevent **accidental re-submissions and network retries**. (For security scenarios involving short-lived verification codes and anti-fraud measures, see the [Opt-In Token example](https://dcb.events/examples/opt-in-token/)).
3. **Zero Infrastructure Overhead**: Eliminates the need for external Redis caches, dedicated token database tables, or background TTL purging scripts.
4. **Reaction Idempotency for Background Systems**: Provides a robust recovery mechanism for event handlers through deterministic, sequence-based reaction tokens (`reaction:{handler}:{sequencePosition}`).
5. **Clean & Testable Design**: Deciders and projectors remain pure, side-effect-free functions operating within declarative, tag-based boundaries.
