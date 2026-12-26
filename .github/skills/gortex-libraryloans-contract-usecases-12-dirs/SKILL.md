---
name: gortex-libraryloans-contract-usecases-12-dirs
description: "Work in the LibraryLoans.Contract/UseCases +12 dirs area — 179 symbols across 25 files (73% cohesion)"
---

# LibraryLoans.Contract/UseCases +12 dirs

179 symbols | 25 files | 73% cohesion

## When to Use

Use this skill when working on files in:
- `benchmarks/Filin.Benchmarks/Domain.cs`
- `playground/DynamicProductPrice/DynamicProductPrice/DomainErrors.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetCopy.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/LendCopy.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/RenewLoan.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReserveBook.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReturnCopy.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/SuspendMember.cs`
- `playground/LibraryLoans/LibraryLoans/Deciders/AddCopyDecider.cs`
- `playground/LibraryLoans/LibraryLoans/Deciders/LendCopyDecider.cs`
- `playground/LibraryLoans/LibraryLoans/Deciders/RenewLoanDecider.cs`
- `playground/LibraryLoans/LibraryLoans/Deciders/ReserveBookDecider.cs`
- `playground/LibraryLoans/LibraryLoans/Deciders/ReturnCopyDecider.cs`
- `playground/LibraryLoans/LibraryLoans/Deciders/SuspendMemberDecider.cs`
- `playground/LibraryLoans/LibraryLoans/DomainErrors.cs`
- `playground/LibraryLoans/LibraryLoans/DomainEvents.cs`
- `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs`
- `playground/PreventRecordDuplication/PreventRecordDuplication/Deciders/PlaceOrderDecider.cs`
- `playground/PreventRecordDuplication/PreventRecordDuplication/DomainErrors.cs`
- `playground/ProductReviews/ProductReviews/DomainErrors.cs`
- `playground/UniqueUsername/UniqueUsername/Deciders/RegisterAccountDecider.cs`
- `playground/UniqueUsername/UniqueUsername/DomainEvents.cs`
- `src/Filin.Abstractions/src/DecideResult.cs`
- `src/Filin.Abstractions/src/IDecider.cs`
- `src/Filin/tests/SampleDomain.cs`

## Key Files

| File | Symbols |
|------|---------|
| `benchmarks/Filin.Benchmarks/Domain.cs` | Decide, state, Decide, command, CreateEntityDecider, ... |
| `playground/DynamicProductPrice/DynamicProductPrice/DomainErrors.cs` | NotFound, productId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetCopy.cs` | CopyId, GetCopy |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/LendCopy.cs` | LendCopy, MemberId, CopyId, DueDate |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/RenewLoan.cs` | BookId, Now, RenewLoan, MemberId, CopyId, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReserveBook.cs` | MemberId, BookId, ReserveBook |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReturnCopy.cs` | ReturnCopy, CopyId, MemberId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/SuspendMember.cs` | SuspendMember, MemberId |
| `playground/LibraryLoans/LibraryLoans/Deciders/AddCopyDecider.cs` | state, Decide, command, command, Decide, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/LendCopyDecider.cs` | Decide, command, command, Decide, MaxConcurrentLoans, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/RenewLoanDecider.cs` | state, command, Decide, RenewLoanDecider, MaxRenewals, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/ReserveBookDecider.cs` | Decide, state, command, Decide, ReserveBookDecider, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/ReturnCopyDecider.cs` | Decide, command, ReturnCopyDecider, Decide, command, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/SuspendMemberDecider.cs` | state, SuspendMemberDecider, Decide, command, command, ... |
| `playground/LibraryLoans/LibraryLoans/DomainErrors.cs` | NotExists, Loan, IsReserved, Member, Copy, ... |
| `playground/LibraryLoans/LibraryLoans/DomainEvents.cs` | MemberSuspended, NewDueDate, CopyAddedToCatalog, CopyId, BookId, ... |
| `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs` | CopyId, builder, err, MapLibraryLoansEndpoints, Problem, ... |
| `playground/PreventRecordDuplication/PreventRecordDuplication/Deciders/PlaceOrderDecider.cs` | state, Decide, PlaceOrderDecider, command, command, ... |
| `playground/PreventRecordDuplication/PreventRecordDuplication/DomainErrors.cs` | AlreadyPlaced, DomainErrors, idempotencyToken, Order |
| `playground/ProductReviews/ProductReviews/DomainErrors.cs` | EmptyLines, Order |
| `playground/UniqueUsername/UniqueUsername/Deciders/RegisterAccountDecider.cs` | command, RegisterAccountDecider, Decide |
| `playground/UniqueUsername/UniqueUsername/DomainEvents.cs` | Username, AccountRegistered |
| `src/Filin.Abstractions/src/DecideResult.cs` | Equals, _value, DecideResult.<init>, @event, GetHashCode, ... |
| `src/Filin.Abstractions/src/IDecider.cs` | IDecider, command, command, Decide, Decide, ... |
| `src/Filin/tests/SampleDomain.cs` | command, state, Decide |

## How to Explore

```
analyze(operation:"communities", id:"community-52")
explore(operation:"context", task:"understand LibraryLoans.Contract/UseCases +12 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
