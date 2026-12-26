---
name: gortex-libraryloans-contract-readmodels-4-dirs
description: "Work in the LibraryLoans.Contract/ReadModels +4 dirs area — 92 symbols across 9 files (88% cohesion)"
---

# LibraryLoans.Contract/ReadModels +4 dirs

92 symbols | 9 files | 88% cohesion

## When to Use

Use this skill when working on files in:
- `playground/LibraryLoans/LibraryLoans.Contract/Primitives/BookId.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/Primitives/MemberId.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/BookReservationsView.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/BookView.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/CopyView.cs`
- `playground/LibraryLoans/LibraryLoans/Projectors/BookViewProjector.cs`
- `playground/LibraryLoans/LibraryLoans/Projectors/CopyViewProjector.cs`
- `playground/Playground.Web.Tests/LibraryLoansIntegrationTests.cs`
- `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs`

## Key Files

| File | Symbols |
|------|---------|
| `playground/LibraryLoans/LibraryLoans.Contract/Primitives/BookId.cs` | value, value, BookId.<init>, TryParse, ToString, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/Primitives/MemberId.cs` | MemberId, value, MemberId.<init>, Value, result, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/BookReservationsView.cs` | BookId, BookReservationsView, ReservingMemberIds |
| `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/BookView.cs` | Id, BookView, ReservingMemberIds |
| `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/CopyView.cs` | BorrowerId, DueDate, CopyView, BookId, Id |
| `playground/LibraryLoans/LibraryLoans/Projectors/BookViewProjector.cs` | state, BookViewProjector, domainEvent, Project, domainEvent, ... |
| `playground/LibraryLoans/LibraryLoans/Projectors/CopyViewProjector.cs` | state, Project, domainEvent, domainEvent, CopyViewProjector, ... |
| `playground/Playground.Web.Tests/LibraryLoansIntegrationTests.cs` | CancelReservationAsync, AddCopy_ShouldReturn422UnprocessableEntity_WhenCopyAlreadyExists, copyId, RenewLoan_ShouldReturn422UnprocessableEntity_WhenBorrowerIsSuspended, copyId, ... |
| `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs` | RenewLoanRequest, CopyId, IsSuspended, IsSuspendRequest, AddCopyRequest, ... |

## Connected Communities

- **DynamicProductPrice.Contract/Primitives +11 dirs** (2 cross-edges)

## InMemoryOnly Examples (issue #64)

In this LibraryLoans view area, `BookViewProjector` and `CopyViewProjector` stay persisted because their event streams grow with the book/copy lifecycle. The example projectors selected for `InMemoryOnly = true` under the cost-based criterion (replaying a few small events is cheaper than `IProjectionStore` load/save) are `AddCopyStateProjector` (single `CopyAddedToCatalog` event) and `MemberStatusStateProjector` (sparse `MemberSuspended`/`MemberReinstated` events).

## How to Explore

```
analyze(operation:"communities", id:"community-73")
explore(operation:"context", task:"understand LibraryLoans.Contract/ReadModels +4 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
