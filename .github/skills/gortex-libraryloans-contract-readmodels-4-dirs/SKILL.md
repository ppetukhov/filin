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
analyze(operation:"communities", id:"community-73")
explore(operation:"context", task:"understand LibraryLoans.Contract/ReadModels +4 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
