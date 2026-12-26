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
| `playground/LibraryLoans/LibraryLoans.Contract/Primitives/BookId.cs` | TryParse, value, BookId.<init>, ToString, value, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/Primitives/MemberId.cs` | result, value, Value, MemberId.<init>, MemberId.<init>, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/BookReservationsView.cs` | BookId, BookReservationsView, ReservingMemberIds |
| `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/BookView.cs` | ReservingMemberIds, Id, BookView |
| `playground/LibraryLoans/LibraryLoans.Contract/ReadModels/CopyView.cs` | Id, BorrowerId, CopyView, BookId, DueDate |
| `playground/LibraryLoans/LibraryLoans/Projectors/BookViewProjector.cs` | state, BookViewProjector, Project, domainEvent, domainEvent, ... |
| `playground/LibraryLoans/LibraryLoans/Projectors/CopyViewProjector.cs` | CopyViewProjector, domainEvent, domainEvent, Project, Project, ... |
| `playground/Playground.Web.Tests/LibraryLoansIntegrationTests.cs` | memberId, AddCopy_ShouldReturn201Created_WhenCopyIsNew, RenewLoan_ShouldReturn200OK_AndExtendDueDate_WhenValid, SetMemberSuspensionAsync, LendCopyAsync, ... |
| `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs` | RenewLoanRequest, CopyId, IsSuspendRequest, AddCopyRequest, LendCopyRequest, ... |

## Connected Communities

- **DynamicProductPrice.Contract/Primitives +11 dirs** (2 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-72")
explore(operation:"context", task:"understand LibraryLoans.Contract/ReadModels +4 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
