---
name: gortex-libraryloans-contract-usecases-13-dirs
description: "Work in the LibraryLoans.Contract/UseCases +13 dirs area — 182 symbols across 26 files (73% cohesion)"
---

# LibraryLoans.Contract/UseCases +13 dirs

182 symbols | 26 files | 73% cohesion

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
- `playground/OptInToken/OptInToken/Deciders/InitiateSignUpDecider.cs`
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
| `benchmarks/Filin.Benchmarks/Domain.cs` | command, CreateEntityDecider, Decide, Decide, state, ... |
| `playground/DynamicProductPrice/DynamicProductPrice/DomainErrors.cs` | NotFound, productId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetCopy.cs` | CopyId, GetCopy |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/LendCopy.cs` | LendCopy, DueDate, CopyId, MemberId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/RenewLoan.cs` | MemberId, BookId, RenewLoan, CopyId, Now, ... |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReserveBook.cs` | ReserveBook, MemberId, BookId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/ReturnCopy.cs` | ReturnCopy, MemberId, CopyId |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/SuspendMember.cs` | SuspendMember, MemberId |
| `playground/LibraryLoans/LibraryLoans/Deciders/AddCopyDecider.cs` | Decide, command, state, AddCopyDecider, Decide, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/LendCopyDecider.cs` | command, state, MaxConcurrentLoans, command, Decide, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/RenewLoanDecider.cs` | Decide, MaxRenewals, state, Decide, command, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/ReserveBookDecider.cs` | command, ReserveBookDecider, command, Decide, state, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/ReturnCopyDecider.cs` | command, Decide, Decide, command, ReturnCopyDecider, ... |
| `playground/LibraryLoans/LibraryLoans/Deciders/SuspendMemberDecider.cs` | SuspendMemberDecider, command, Decide, Decide, state, ... |
| `playground/LibraryLoans/LibraryLoans/DomainErrors.cs` | copyId, Loan, Copy, memberId, copyId, ... |
| `playground/LibraryLoans/LibraryLoans/DomainEvents.cs` | CopyId, CopyId, BookId, MemberSuspended, CopyAddedToCatalog, ... |
| `playground/OptInToken/OptInToken/Deciders/InitiateSignUpDecider.cs` | Decide, command, InitiateSignUpDecider |
| `playground/Playground.Web/Endpoints/LibraryLoansEndpoints.cs` | CopyId, Problem, builder, err, MemberId, ... |
| `playground/PreventRecordDuplication/PreventRecordDuplication/Deciders/PlaceOrderDecider.cs` | command, Decide, state, Decide, PlaceOrderDecider, ... |
| `playground/PreventRecordDuplication/PreventRecordDuplication/DomainErrors.cs` | Order, idempotencyToken, AlreadyPlaced, DomainErrors |
| `playground/ProductReviews/ProductReviews/DomainErrors.cs` | EmptyLines, Order |
| `playground/UniqueUsername/UniqueUsername/Deciders/RegisterAccountDecider.cs` | Decide, command, RegisterAccountDecider |
| `playground/UniqueUsername/UniqueUsername/DomainEvents.cs` | AccountRegistered, Username |
| `src/Filin.Abstractions/src/DecideResult.cs` | message, error, IsSuccess, events, DecideResult.<init>, ... |
| `src/Filin.Abstractions/src/IDecider.cs` | command, TCommand, state, command, Decide, ... |
| `src/Filin/tests/SampleDomain.cs` | Decide, command, state |

## How to Explore

```
analyze(operation:"communities", id:"community-50")
explore(operation:"context", task:"understand LibraryLoans.Contract/UseCases +13 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
