# Library Loans — Dynamic Consistency Boundaries (DCB) with Filin

[English](LibraryLoans.md) | [Русский](../../ru/examples/LibraryLoans.md)

This repository contains a complete, production-ready implementation of the **Library Loans** example based on the specification from [dcb.events/examples/library-loans/](https://dcb.events/examples/library-loans/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In a library loan management system, business domain rules span multiple domain concepts (`Copy`, `Book`, `Member`) simultaneously:

1. **Copy Lending Limits**: A physical book copy can only be lent while available in the catalog, and a member can borrow at most **3 active copies** at any time.
2. **Loan Renewal Constraints**: A loan can be renewed at most **2 times**, provided the borrowing member is **not suspended**, and the book title has **no active reservations**.
3. **Chained Lookups (Chained Reads)**: When scanning a copy barcode for renewal, the system only receives the `CopyId`. The borrower (`MemberId`) and the book title (`BookId`) must be dynamically discovered from the copy's state before their respective invariants (suspension status, reservations) can be checked.
4. **Book Reservations**: Reservations are placed on a book work (`BookId`), not on a physical copy (`CopyId`). Cancelling a reservation immediately unblocks loan renewals for that book title.

### The Core Problem in Event Sourcing & DDD:

How do you enforce strong consistency across multiple entities (e.g., verifying `Copy` availability, `Member` loan limit and suspension status, AND `Book` reservations during `RenewLoan`) without:
- Creating a single massive aggregate root (`LibraryAggregate` or `BookAggregate`) that causes severe database lock contention?
- Introducing race conditions where a suspended member successfully renews a loan or a copy is renewed while reserved?
- Relying on eventual consistency and complex compensating transactions to revoke invalid renewals after the fact?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle multi-entity invariants through one of three trade-offs:

### 1. Copy Aggregate with Read Model Queries

- **Mechanism**: Let the `Copy` aggregate handle loans and renewals, querying an out-of-band Read Model to verify member suspension or book reservations.
- **Drawback**: Eventual consistency race conditions. If a member is suspended or a book is reserved concurrently, the read model lag allows the renewal to proceed, violating business invariants.

### 2. Monolithic Aggregate Root (e.g., `Book` or `Library` Aggregate)

- **Mechanism**: Group all copies, reservations, and member loans into a single `BookAggregate` or `LibraryAggregate`.
- **Drawback**: Every loan, return, renewal, and reservation for a popular book competes for the same event stream lock. Optimistic concurrency exceptions skyrocket under high traffic. Furthermore, member suspension spans across different books and remains outside a `BookAggregate` boundary.

### 3. Eventual Consistency with Compensating Actions

- **Mechanism**: Allow the `RenewLoan` command to succeed immediately and issue compensating actions (e.g., revoke/cancel renewal) asynchronously if a rule violation is detected later.
- **Drawback**: High operational complexity, poor user experience (reversing a physical loan extension after telling the user it succeeded), and potential real-world policy conflicts.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed, static aggregate roots, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries & Real Chained Reads

`RenewLoan` declares only the copy tag known from the scanned barcode; member and book identifiers are derived by chained reads:
```csharp
public sealed partial record RenewLoan(
    [EventTag("copy")] CopyId CopyId,
    DateTimeOffset Now,
    int Days) : ICommand<RenewLoanState>;
```
`RenewLoanStateProjector` is a chained projector descriptor with three independent stages. Stage 1 reads copy loan state from `copy:{copyId}`; stage 2 derives `member:{borrowerId}` from `CopyLoanState.BorrowerId`; stage 3 derives `book:{bookId}` from `CopyLoanState.BookId`:
```csharp
public sealed record RenewLoanState
{
    public CopyLoanState? Copy { get; init; }
    public MemberStatusState? Member { get; init; }
    public ReserveBookState? Book { get; init; }
}

[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
[ChainStage(3, typeof(ReserveBookStateProjector), nameof(RenewLoanState.Book))]
[ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
```
When `RenewLoan` executes, `StateManager` runs the stages to a fixed point and composes the nullable stage states. `CommandHandler` appends with the union of all accumulated stage queries (`copy`, derived `member`, derived `book`) and `After` set to the first-read checkpoint. A concurrent event matching any of those queries after the checkpoint either aborts the load early and retries without running the decider, or conflicts at append time and retries. The request body contains only `days`; member and book identifiers are never sent by the caller.

#### 2. Stage Projectors and Decision State

Each stage is an ordinary projector with its own state:
- `CopyLoanStateProjector` projects copy events into `CopyLoanState { BookId?, BorrowerId?, RenewalCount, DueDate? }`.
- `MemberStatusStateProjector` projects member suspension events into `MemberStatusState { IsSuspended }`.
- `ReserveBookStateProjector` projects reservation events into `ReserveBookState { ReservingMemberIds }`.

The composite `RenewLoanState` is only kept in memory for the command attempt; chained descriptors are generated with `InMemoryOnly = true` and bypass `IProjectionStore` and the projection cache.

The decider validates all invariants deterministically. `Decide(command)` is used only when every stage is empty (no composite state); otherwise `Decide(command, state)` handles nullable sub-states:
```csharp
public static DecideResult Decide(RenewLoan command) =>
    DomainErrors.Copy.NotLent(command.CopyId);

public static DecideResult Decide(RenewLoan command, RenewLoanState state)
{
    var copy = state.Copy;

    if (copy?.BorrowerId is not { } borrowerId)
    {
        return DomainErrors.Copy.NotLent(command.CopyId);
    }

    if (copy.RenewalCount >= MaxRenewals)
    {
        return DomainErrors.Loan.AlreadyRenewedTwice(command.CopyId);
    }

    if (state.Member?.IsSuspended == true)
    {
        return DomainErrors.Member.IsSuspended(borrowerId);
    }

    if (state.Book is { ReservingMemberIds.IsEmpty: false } && copy.BookId is { } bookId)
    {
        return DomainErrors.Book.IsReserved(bookId);
    }

    var baseDate = copy.DueDate ?? DateOnly.FromDateTime(command.Now.UtcDateTime);
    var newDueDate = baseDate.AddDays(command.Days);

    return new V1.LoanRenewed(command.CopyId, newDueDate).ToDcbEvent(command);
}
```
Because the web endpoint no longer pre-queries the copy, renewing an unknown or unborrowed copy returns `COPY_NOT_LENT` through the `Decide(command)` fallback instead of `COPY_NOT_EXISTS`.

#### 3. Stage Projector Queries

Each stage projector owns its query definition and tag parameters; the chain descriptor only maps tag sources to those parameters:
```csharp
[Projector("CopyLoanStateProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters(1, "copy")]
sealed partial class CopyLoanStateProjector : IProjector<CopyLoanState>;

[Projector("MemberStatusStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(1, "member")]
sealed partial class MemberStatusStateProjector : IProjector<MemberStatusState>;

[Projector("ReserveBookStateProjector")]
[QueryEventTypes(1, "BookReserved", "ReservationCancelled")]
[QueryTagParameters(1, "book")]
sealed partial class ReserveBookStateProjector : IProjector<ReserveBookState>;
```
Chained descriptors register automatically in the generated type manifest under the composite state type; `Playground.Web` registers the LibraryLoans assembly with `AddTypeManifestAssembly`. See the [Chained Reads guide](../chained-reads.md) for the full contract, runtime guarantees and limitations.

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses.

#### 6. In-Memory Projections

`AddCopyStateProjector` (a single `CopyAddedToCatalog` event) and `MemberStatusStateProjector` (sparse `MemberSuspended`/`MemberReinstated` events) are marked `InMemoryOnly = true`. Their tiny event sets are cheaper to replay than to load from and save to `IProjectionStore`. The chained descriptor `RenewLoanStateProjector` is always in-memory only (`IChainedProjector<TState>.InMemoryOnly == true`) and its chain loads bypass `IProjectionStore` and `LRUCache`; composite and stage chain state are never persisted. Larger copy, book, and member projections stay persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /library-loans/copies` — Get all physical book copies in catalog (`200 OK`)
- `POST /library-loans/copies` — Add a copy to catalog (`201 Created`)
- `GET /library-loans/copies/{copyId}` — Get a physical copy by barcode (`200 OK`)
- `PUT /library-loans/copies/{copyId}/loan` — Lend a copy to a member (`200 OK`)
- `DELETE /library-loans/copies/{copyId}/loan` — Return a lent copy (`204 No Content`)
- `PATCH /library-loans/copies/{copyId}/loan` — Renew an active loan using only the copy identifier and `{ "days": N }`; returns `LoanResponse(copyId, memberId, dueDate)` (`200 OK`)
- `GET /library-loans/books` — Get all registered book works and active reservations (`200 OK`)
- `GET /library-loans/books/{bookId}` — Get book work details and active reservations (`200 OK`)
- `PUT /library-loans/books/{bookId}/reservations/{memberId}` — Reserve a book work (`201 Created`)
- `DELETE /library-loans/books/{bookId}/reservations/{memberId}` — Cancel a book reservation (`200 OK`)
- `GET /library-loans/members` — Get all library members (`200 OK`)
- `GET /library-loans/members/{memberId}` — Get member account details and active loans (`200 OK`)
- `PUT /library-loans/members/{memberId}/suspension` — Set member suspension status (`200 OK`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** resolves the classic trade-off between consistency and concurrency in Event-Sourced architectures:

1. **High Concurrency**: Unrelated copies, books, and members execute completely in parallel without lock contention.
2. **Chained Reads Capability**: Commands can dynamically discover entity identifiers (`BorrowerId`, `BookId`) from earlier stage state while preserving a single atomic consistency boundary over the accumulated query union and first-read checkpoint.
3. **Strong Invariant Guarantees**: Multi-entity constraints (borrower loan limit of 3 copies, renewal limit of 2, suspension checks, and reservation locks) are guaranteed strongly consistent within their dynamic boundary.
4. **Clean Domain Logic**: Deciders, stage projectors and chain descriptors remain declarative, side-effect-free, and highly testable.
5. **Declarative Boundaries**: Boundaries and chained stages are configured declaratively using attributes (`[EventTag]`, `[QueryTagParameters]`, `[ChainedProjector]`, `[ChainStage]`, `[ChainStageTag]`), eliminating boilerplate storage locking code.
