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

## Chained Reads (issue #66)

Chained reads let a command or query derive later query tags from state read earlier in the same attempt (see `docs/en/chained-reads.md` and `docs/ru/chained-reads.md`):

- Contracts in `src/Filin.Abstractions/src`: `IChainedProjector<TState> : IProjector<TState>`, `[ChainedProjector]` (`Name`/`Version` only, no public `InMemoryOnly`), `[ChainStage]`, `[ChainStageTag]` (`FromStage`/`FromState`/`From`), `ReadResult`, and `IEventStore.ReadWithCheckpointAsync`.
- Generator and analyzers in `src/Filin.Abstractions/gen/Filin.Generators`: `CodeGenerator.ChainParser.cs` and `CodeGenerator.ChainEmitter.cs` emit `Chains.g.cs` with `ChainStageCount`, `GetStageQuery(int, Tags, TState?)`, `GetQuery`, `GetProjectionId`, stage-dispatched `Project`, `InMemoryOnly => true`, and type-manifest registration. The composite state must be an accessible non-abstract class/record class with a public parameterless constructor (struct/record struct is `FILIN206`); `GetStageQuery` returns an empty query for a null composite state and otherwise omits only query items affected by a missing source state/nullable scalar/empty collection (empty when no items remain, independent items preserved). New diagnostics `FILIN206` (invalid chained projector declaration), `FILIN207` (invalid chain stage tag source), `FILIN208` (duplicate event type across stages); adapted `FILIN203`/`FILIN204`/`FILIN205`/`FILIN401`/`FILIN403`/`FILIN404`/`FILIN501` (command tags are consumed only by command-sourced `[ChainStageTag]` entries).
- Runtime in `src/Filin/src`: `ChainStateLoader<TState>` under `StateManager.LoadStateAsync` runs stages to a fixed point (max 32 expansion iterations -> `MediatorException`), keeps per-stage `EventPosition`-ordered deduplicated buffers, reprojects a stage from its full buffer when new events arrive, unions accumulated queries monotonically, captures the first-read checkpoint as `HighWatermark`, and flags later events with `Position > highWatermark` as early conflicts without state. Chain loads bypass `LRUCache` and `IProjectionStore`; composite and stage chain state are never persisted.
- `CommandHandler` appends chain commands with `AppendCondition(accumulatedQuery, highWatermark)` and retries early or append conflicts through the existing bounded conflict loop (max 10 conflicts, `MediatorException("Too many conflicts")`); non-chain behavior is unchanged. `QueryHandler` loads chained `IQuery<T>` without checkpoint conflict checks or append conditions.
- PostgreSQL in `src/Filin.EventStore.Postgres/src`: `EventStore.ReadWithCheckpointAsync` uses the `dcb_read_events_with_checkpoint` SQL functions (filtering variadic overload and blind overload) from one statement snapshot; keep the packaged `PostgreSQL-EventStore.sql` and `postgres/init/11_init_event_store.sql` in sync.
- Reference example: `playground/LibraryLoans` `RenewLoan(CopyId, Now, Days)` with command-sourced copy stage and member/book stages derived from `CopyLoanState.BorrowerId`/`BookId`; `docs/en/examples/LibraryLoans.md` and `docs/ru/examples/LibraryLoans.md` describe the final API.

## How to Explore

```
analyze(operation:"communities", id:"community-50")
explore(operation:"context", task:"understand LibraryLoans.Contract/UseCases +13 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
