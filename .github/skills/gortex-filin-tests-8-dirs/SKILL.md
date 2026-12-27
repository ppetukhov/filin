---
name: gortex-filin-tests-8-dirs
description: "Work in the Filin/tests +8 dirs area — 264 symbols across 38 files (76% cohesion)"
---

# Filin/tests +8 dirs

264 symbols | 38 files | 76% cohesion

## When to Use

Use this skill when working on files in:
- `benchmarks/Filin.Benchmarks/BenchmarkHost.cs`
- `src/Filin.Abstractions/src/IMediator.cs`
- `src/Filin.Abstractions/src/IWithQueryTags.cs`
- `src/Filin.Abstractions/src/Storage/DataFlow/IAppendEventsBlock.cs`
- `src/Filin.Abstractions/src/Storage/IProjectionStore.cs`
- `src/Filin.Abstractions/src/Storage/Projection.cs`
- `src/Filin/src/CommandHandler.cs`
- `src/Filin/src/Configuration/FilinOptions.cs`
- `src/Filin/src/Configuration/FilinOptionsProvider.cs`
- `src/Filin/src/HandlersFactory.cs`
- `src/Filin/src/Internal/DeciderProxy.cs`
- `src/Filin/src/Internal/IProjectorProxy.cs`
- `src/Filin/src/Internal/ProjectorProxy.cs`
- `src/Filin/src/Internal/SaveProjectionBlock.cs`
- `src/Filin/src/Internal/StateManager.cs`
- `src/Filin/src/Internal/StateMetadata.cs`
- `src/Filin/src/Internal/StateStatus.cs`
- `src/Filin/src/Mediator.cs`
- `src/Filin/src/QueryHandler.cs`
- `src/Filin/tests/ActiveCoursesProjectorTests.cs`
- `src/Filin/tests/CommandHandlerTests.cs`
- `src/Filin/tests/FilinOptionsProviderTests.cs`
- `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs`
- `src/Filin/tests/HandlersFactoryTests.cs`
- `src/Filin/tests/Integration/FilinPostgresIntegrationTests.cs`
- `src/Filin/tests/MediatorTests.cs`
- `src/Filin/tests/ProjectorProxyTests.cs`
- `src/Filin/tests/QueryHandlerAdditionalTests.cs`
- `src/Filin/tests/QueryHandlerTests.cs`
- `src/Filin/tests/SampleDomain.cs`
- `src/Filin/tests/SaveProjectionBlockTests.cs`
- `src/Filin/tests/StateManagerTests.cs`
- `src/Filin/tests/StateMetadataAndStatusTests.cs`
- `src/Filin/tests/StubAppendEventsBlock.cs`
- `src/Filin/tests/StubEventStore.cs`
- `src/Filin/tests/SubscribeStudentToCourseDeciderTests.cs`
- `src/Filin/tests/TestDomain.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `benchmarks/Filin.Benchmarks/BenchmarkHost.cs` | Mediator |
| `src/Filin.Abstractions/src/IMediator.cs` | IMediator |
| `src/Filin.Abstractions/src/IWithQueryTags.cs` | GetTags |
| `src/Filin.Abstractions/src/Storage/DataFlow/IAppendEventsBlock.cs` | IAppendEventsBlock |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | SaveAsync, projections, cancellationToken |
| `src/Filin.Abstractions/src/Storage/Projection.cs` | Projection, Position, Timestamp, Id, Payload |
| `src/Filin/src/CommandHandler.cs` | Dispose, request, ApplyEventsToState |
| `src/Filin/src/Configuration/FilinOptions.cs` | DeciderProxyTypes, FilinOptions, ProjectorProxyTypes |
| `src/Filin/src/Configuration/FilinOptionsProvider.cs` | FilinOptionsProvider, options, Configure |
| `src/Filin/src/HandlersFactory.cs` | key, HandlersFactory, CreateStateManagerInstance, CreateCommandHandler, CreateDeciderInvokerInstance, ... |
| `src/Filin/src/Internal/DeciderProxy.cs` | DeciderProxy, TState, TCommand, TDecider |
| `src/Filin/src/Internal/IProjectorProxy.cs` | ProjectorId, GetProjectionId, TState, tags, IProjectorProxy, ..., InMemoryOnly |
| `src/Filin/src/Internal/ProjectorProxy.cs` | TProjector, GetQuery, ProjectorProxy, ProjectorId, GetProjectionId, ..., InMemoryOnly |
| `src/Filin/src/Internal/SaveProjectionBlock.cs` | ex, loggerFactory, Fault, LogSaveBatchFailed, messageHeader, ... |
| `src/Filin/src/Internal/StateManager.cs` | projectionId, Dispose, SaveStateBlock, Metadata, _disposable, ..., _inMemoryOnly |
| `src/Filin/src/Internal/StateMetadata.cs` | Position, Timestamp, Status, StateMetadata |
| `src/Filin/src/Internal/StateStatus.cs` | StateStatus, Created, Unchanged, Updated |
| `src/Filin/src/Mediator.cs` | TCommand, ExecuteAsync, Mediator, cancellationToken, TState, ... |
| `src/Filin/src/QueryHandler.cs` | Dispose |
| `src/Filin/tests/ActiveCoursesProjectorTests.cs` | Project_SubsequentCourseCreatedEvent_ShouldAddCourseToExistingState, Project_InitialCourseCreatedEvent_ShouldInitializeStateWithCourse, ActiveCoursesProjectorTests, payload, CreateSequencedEvent |
| `src/Filin/tests/CommandHandlerTests.cs` | CommandHandlerTests, Dispose_MultipleCalls_ShouldBeIdempotent, ExecuteAsync_WhenDisposed_ShouldThrowObjectDisposedException, ExecuteAsync_WhenLoadStateBlockCompleted_ShouldThrowMediatorException |
| `src/Filin/tests/FilinOptionsProviderTests.cs` | Configure_WithMultipleEntries_ShouldRegisterAllMappings, Configure_ShouldRegisterProjectorAndDeciderProxyTypes, Configure_WithEmptyManifest_ShouldProduceEmptyMappings, FilinOptionsProviderTests |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | AddTypeManifestAssembly_WithEmptyOrUnattributedAssembly_ShouldNotRegisterProviders, AddTypeManifestAssembly_ShouldReturnSameCollection, AddFilin_ShouldRegisterRequiredCoreServices, AddTypeManifestAssembly_ShouldRegisterProvidersForAssembly, FilinServiceCollectionExtensionsTests, ... |
| `src/Filin/tests/HandlersFactoryTests.cs` | CreateCommandHandler_ShouldCacheAndReturnSameInstance, HandlersFactoryTests, Dispose_ShouldDisposeAllCachedHandlersAndManagers, CreateCommandHandler_WhenDeciderNotRegistered_ShouldThrowInvalidOperationException, CreateFactory, ... |
| `src/Filin/tests/Integration/FilinPostgresIntegrationTests.cs` | Execute_BusinessErrors_ShouldReturnFailuresWithoutAppendingEvents |
| `src/Filin/tests/MediatorTests.cs` | SendAsync_NullCommand_ShouldThrowArgumentNullException, CreateServiceProvider, QueryAsync_NullQuery_ShouldThrowArgumentNullException, tags, QueryAsync_ValidQuery_ShouldReturnExpectedResult, ... |
| `src/Filin/tests/ProjectorProxyTests.cs` | Proxy_Properties_ShouldReturnTargetProjectorMetadata, Proxy_QueryAndProjectionId_ShouldDelegateToProjector |
| `src/Filin/tests/QueryHandlerAdditionalTests.cs` | WaitForCacheAsync, cache, predicate, projectionId |
| `src/Filin/tests/QueryHandlerTests.cs` | QueryAsync_WhenDisposed_ShouldThrowObjectDisposedException, QueryAsync_WhenLoadStateBlockCompleted_ShouldThrowMediatorException, QueryAsync_WhenStateIsNull_ShouldReturnNullWithoutSaving, QueryAsync_WhenStateIsLoaded_ShouldReturnStateAndPostToSaveBlock, QueryHandlerTests, ... |
| `src/Filin/tests/SampleDomain.cs` | command, Name, CourseId, CourseId, ActiveCoursesProjector, ... |
| `src/Filin/tests/SaveProjectionBlockTests.cs` | Dispose_MultipleCalls_ShouldBeIdempotent |
| `src/Filin/tests/StateManagerTests.cs` | payload, timestamp, ApplyEvent_WithNullState_ShouldProjectInitialStateAndSetCreatedStatus, Dispose_ShouldBeIdempotentAndNotThrow, CreateSequencedEvent, ... |
| `src/Filin/tests/StateMetadataAndStatusTests.cs` | StateMetadata_ShouldInitializeCorrectly, StateMetadataAndStatusTests |
| `src/Filin/tests/StubAppendEventsBlock.cs` | Completion, StubAppendEventsBlock, _inputSingleBlock, _outputBlock, _inputBatchBlock |
| `src/Filin/tests/StubEventStore.cs` | _lock, StubEventStore |
| `src/Filin/tests/SubscribeStudentToCourseDeciderTests.cs` | Decide_StudentNotFound_ShouldReturnStudentNotFoundError, SubscribeStudentToCourseDeciderTests, Decide_FallbackWithoutState_ShouldReturnCourseNotFound, Decide_ValidSubscription_ShouldProduceEvent |
| `src/Filin/tests/TestDomain.cs` | tags, tags, ProjectInitial, ProjectNext, DelegateProjectorProxy, ..., InMemoryOnly |
| `src/Filin/tests/TestSupport.cs` | _savedBatches, SavedBatches, _savedSingle, SavedSingle |

## Entry Points

- `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs::FilinServiceCollectionExtensionsTests.AddFilin_ShouldRegisterOptionsProvidersAndSerializerKey`

## Connected Communities

- **Filin/tests +3 dirs · TestState** (10 cross-edges)
- **Filin/src +2 dirs** (4 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (4 cross-edges)
- **Filin/tests +3 dirs · Set** (3 cross-edges)
- **Filin/tests · StartAsync** (2 cross-edges)
- **Filin.EventStore.Postgres/src +11 dirs** (2 cross-edges)
- **tests/Integration +8 dirs** (1 cross-edges)

## InMemoryOnly Projectors

`[Projector("...", InMemoryOnly = true)]` opts a projection out of `IProjectionStore` persistence (issue #62):

- `ProjectorAttribute.InMemoryOnly` (default `false`) is parsed by `CodeGenerator.ProjectorIdParser`.
- `CodeGenerator.ProjectorIdEmitter` emits `static public bool InMemoryOnly { get; }` alongside `ProjectorId`.
- `IProjector<TState>.InMemoryOnly` is forwarded by `IProjectorProxy<TState>` / `ProjectorProxy<TProjector, TState>`.
- `StateManager<TState>` (`_inMemoryOnly`) skips `IProjectionStore.LoadAsync` and save calls while keeping `LRUCache` and event replay; existing stored rows are ignored and core `ClearAsync` is not invoked.
- If every projector is `InMemoryOnly`, `IProjectionStore` / `AddProjectionStoreAdoNet()` can be omitted.

### Choosing InMemoryOnly in Examples (issue #64)

All projections are derived from the event log; choose `InMemoryOnly` by cost, not by read-model vs decision-state role: mark one-shot/ephemeral projections or projections that receive only a few small events, where replaying them is cheaper than `IProjectionStore` load/save. Larger, long-lived, or unbounded projections stay persisted, and `AddProjectionStoreAdoNet()` remains registered in the playground and QuickStart.

Examples marked `InMemoryOnly = true`: `OrderViewProjector` (DynamicProductPrice); `CreateCourseStateProjector`, `RegisterStudentProjector` (Edu); `InvoiceViewProjector` (InvoiceNumber); `AddCopyStateProjector`, `MemberStatusStateProjector` (LibraryLoans); `OptInStateProjector`, `OptInViewProjector` (OptInToken); `OrderPlacementStateProjector`, `OrderViewProjector` (PreventRecordDuplication); `PlaceOrderStateProjector`, `ProductDelistStateProjector`, `ProductReviewStateProjector`, `ReviewViewProjector` (ProductReviews); `AccountStateProjector`, `AccountViewProjector`, `UsernameChangeStateProjector`, `UsernameStateProjector` (UniqueUsername); `CreateCourseProjector`, `RegisterStudentProjector` (QuickStart).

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
analyze(operation:"communities", id:"community-299")
explore(operation:"context", task:"understand Filin/tests +8 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin/tests/FilinServiceCollectionExtensionsTests.cs::FilinServiceCollectionExtensionsTests.AddFilin_ShouldRegisterOptionsProvidersAndSerializerKey"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
