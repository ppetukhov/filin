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
| `benchmarks/Filin.Benchmarks/Domain.cs` | Decide, command, state, command, Decide, ... |
| `playground/DynamicProductPrice/DynamicProductPrice/DomainErrors.cs` | productId, NotFound |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetCopy.cs` | GetCopy, CopyId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/LendCopy.cs` | DueDate, LendCopy, CopyId, MemberId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/RenewLoan.cs` | BookId, RenewLoan, MemberId, CopyId, Days, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReserveBook.cs` | BookId, MemberId, ReserveBook |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReturnCopy.cs` | ReturnCopy, CopyId, MemberId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/SuspendMember.cs` | MemberId, SuspendMember |
| `playground/LibraryLoans/LibraryLoans/Deciders/AddCopyDecider.cs` | command, state, Decide, AddCopyDecider, Decide, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/LendCopyDecider.cs` | Decide, LendCopyDecider, command, Decide, MaxConcurrentLoans, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/RenewLoanDecider.cs` | MaxRenewals, Decide, RenewLoanDecider, state, command, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/ReserveBookDecider.cs` | ReserveBookDecider, Decide, state, command, Decide, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/ReturnCopyDecider.cs` | command, state, Decide, command, Decide, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/SuspendMemberDecider.cs` | state, Decide, SuspendMemberDecider, Decide, command, ... |
| `playground/LibraryLoans/LibraryLoans/DomainErrors.cs` | AlreadyExists, IsSuspended, Loan, Member, copyId, ... |
| `playground/LibraryLoans/LibraryLoans/DomainEvents.cs` | CopyId, MemberId, LoanRenewed, MemberSuspended, MemberId, ... |
| `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs` | err, DueDate, MemberId, LibraryLoansEndpoints, MapLibraryLoansEndpoints, ... |
| `playground/PreventRecordDuplication/PreventRecordDuplication/Deciders/PlaceOrderDecider.cs` | Decide, PlaceOrderDecider, Decide, command, command, ... |
| `playground/PreventRecordDuplication/PreventRecordDuplication/DomainErrors.cs` | Order, DomainErrors, idempotencyToken, AlreadyPlaced |
| `playground/ProductReviews/ProductReviews/DomainErrors.cs` | Order, EmptyLines |
| `playground/UniqueUsername/UniqueUsername/Deciders/RegisterAccountDecider.cs` | Decide, command, RegisterAccountDecider |
| `playground/UniqueUsername/UniqueUsername/DomainEvents.cs` | AccountRegistered, Username |
| `src/Filin.Abstractions/src/DecideResult.cs` | FromValueTuple, DecideResult, IsSuccess, GetHashCode, _errorMessage, ... |
| `src/Filin.Abstractions/src/IDecider.cs` | TState, IDecider, TCommand, Decide, command, ... |
| `src/Filin/tests/SampleDomain.cs` | Decide, state, command |

## How to Explore

```
analyze(operation:"communities", id:"community-50")
explore(operation:"context", task:"understand LibraryLoans.Contract/UseCases +12 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
