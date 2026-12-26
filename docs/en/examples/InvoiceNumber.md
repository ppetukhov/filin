# Invoice Number — Dynamic Consistency Boundaries (DCB) with Filin

[English](InvoiceNumber.md) | [Русский](../../ru/examples/InvoiceNumber.md)

This repository contains a complete, production-ready implementation of the **Invoice Number** example based on the specification from [dcb.events/examples/invoice-number/](https://dcb.events/examples/invoice-number/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In financial and accounting systems, issuing invoices requires allocating unique numbers that form an **unbroken, gapless sequence** (1, 2, 3, ...).

Business domain rules require:

1. **Strict Monotonic Sequence**: Each new invoice within a series must be assigned the exact successor number (`N + 1`) of the highest previous invoice number (`N`).
2. **No Sequence Gaps Allowed**: Missing or skipped numbers in invoice sequences violate regulatory, audit, and tax compliance standards.
3. **Unique Invoice Identification**: Each invoice must have a unique identifier (`InvoiceId`), and duplicate requests must be rejected atomically.

### The Core Problem in Event Sourcing & DDD:

How do you generate strict, gapless sequence numbers across concurrent requests without:
- Creating a single global aggregate root or database lock that serializes all invoice creation and severely degrades throughput?
- Introducing sequence gaps caused by aborted transactions or optimistic concurrency retries?
- Relying on out-of-band relational auto-increment counters that bypass Event Sourcing decision models?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle gapless sequence generation through one of three trade-offs:

### 1. Global Sequence Aggregate / Single Stream Locking

- **Mechanism**: Route all invoice generation commands through a single `InvoiceSequenceAggregate` or lock a global database record (`SELECT FOR UPDATE`).
- **Drawback**: High database lock contention. Every concurrent request to issue an invoice must wait in line. Under high load, optimistic concurrency exceptions skyrocket and system throughput plummets.

### 2. Relational Auto-Increment Columns / SQL Sequences

- **Mechanism**: Rely on database-level `AUTO_INCREMENT` or PostgreSQL `SEQUENCE` objects before emitting events.
- **Drawback**: Aborted transactions and rollbacks leave permanent gaps in SQL auto-increment sequences, violating strict gapless tax compliance. Furthermore, it bypasses Event Sourcing principles and couples decision logic to relational storage.

### 3. Asynchronous Pre-Allocation / Worker Batches

- **Mechanism**: Pre-allocate blocks of sequence numbers to worker processes or issue numbers asynchronously via background workers.
- **Drawback**: If a worker node crashes after pre-allocating a block of numbers, those numbers are permanently lost, leaving gaps in the financial ledger.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed, static aggregate roots or global locks, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries

Commands declare affected domain tags via attributes:
```csharp
public sealed partial record CreateInvoice(
    [EventTag("invoice")] InvoiceId InvoiceId,
    [EventTag("series")] SeriesId SeriesId,
    string CustomerName,
    decimal Amount) : ICommand<CreateInvoiceState>;
```
When `CreateInvoice` is executed, Filin dynamically forms a consistency boundary containing events tagged with `invoice:{invoiceId}` **AND** `series:{seriesId}`. This guarantees that sequence numbers are calculated atomically within the targeted series while allowing independent series to generate numbers in parallel.

#### 2. Specialized Decision States & Deciders

Instead of loading full aggregate history or unrelated event streams into memory, `CreateInvoiceStateProjector` projects events matching the dynamic tags into a lightweight decision state (`CreateInvoiceState`):
```csharp
public sealed record CreateInvoiceState
{
    public ImmutableHashSet<InvoiceId> ExistingInvoiceIds { get; init; } = ImmutableHashSet<InvoiceId>.Empty;
    public int CurrentMaxNumber { get; init; }

    public bool HasInvoice(InvoiceId invoiceId) => ExistingInvoiceIds.Contains(invoiceId);
    public int NextNumber => CurrentMaxNumber + 1;
}
```
The decider validates uniqueness and allocates the next gapless number deterministically:
```csharp
public static DecideResult Decide(CreateInvoice command, CreateInvoiceState state)
{
    if (state.HasInvoice(command.InvoiceId))
        return DomainErrors.Invoice.AlreadyExists(command.InvoiceId);

    if (command.Amount <= 0)
        return DomainErrors.Invoice.InvalidAmount(command.Amount);

    return new V1.InvoiceCreated(
        command.InvoiceId,
        command.SeriesId,
        state.NextNumber,
        command.CustomerName,
        command.Amount).ToDcbEvent(command);
}
```

#### 3. Optimized Sequence State Loading (Last Event / Snapshots)

To determine the next sequence number (`CurrentMaxNumber + 1`), Filin projects only the relevant `InvoiceCreated` events. For high-volume series, DCB-compliant event stores optimize loading by querying backwards to fetch only the last matching event or utilizing state snapshots, ensuring $O(1)$ query performance.

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses.

#### 6. In-Memory Projections

`InvoiceViewProjector` is marked `InMemoryOnly = true` because each invoice view is built from a single `InvoiceCreated` event. Replaying that event is cheaper than a projection store round-trip; the series sequence state and invoice list stay persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `POST /invoicing/invoices` — Issue a new invoice with an automatically allocated gapless sequence number (`201 Created`)
- `GET /invoicing/invoices` — Retrieve all issued invoices (`200 OK`)
- `GET /invoicing/invoices/{invoiceId}` — Retrieve details for a specific invoice (`200 OK`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** resolves the classic trade-off between consistency and concurrency in Event-Sourced sequence generation:

1. **High Concurrency & Series Isolation**: Independent sequence streams (e.g., per region or fiscal year) execute completely in parallel without global lock contention.
2. **Gapless Monotonic Guarantees**: Guarantees strict numerical continuity (1, 2, 3...) required for financial and tax compliance.
3. **Clean Domain Logic**: Deciders and projectors remain pure, side-effect-free, and highly testable functions.
4. **Declarative Boundaries**: Boundaries are configured declaratively using attributes (`[EventTag]`, `[QueryTagParameters]`), eliminating boilerplate sequence storage locking code.
