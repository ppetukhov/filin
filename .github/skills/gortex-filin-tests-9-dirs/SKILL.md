---
name: gortex-filin-tests-9-dirs
description: "Work in the Filin/tests +9 dirs area — 251 symbols across 35 files (76% cohesion)"
---

# Filin/tests +9 dirs

251 symbols | 35 files | 76% cohesion

## When to Use

Use this skill when working on files in:
- `benchmarks/Filin.Benchmarks/BenchmarkHost.cs`
- `src/Filin.Abstractions/src/Annotations/TypeManifestProviderAttribute.cs`
- `src/Filin.Abstractions/src/Configuration/ITypeManifestProvider.cs`
- `src/Filin.Abstractions/src/IMediator.cs`
- `src/Filin.Abstractions/src/IWithQueryTags.cs`
- `src/Filin.Abstractions/src/Storage/DataFlow/IAppendEventsBlock.cs`
- `src/Filin/src/CommandHandler.cs`
- `src/Filin/src/Configuration/FilinOptions.cs`
- `src/Filin/src/Configuration/FilinOptionsProvider.cs`
- `src/Filin/src/HandlersFactory.cs`
- `src/Filin/src/Internal/DeciderProxy.cs`
- `src/Filin/src/Internal/IProjectorProxy.cs`
- `src/Filin/src/Internal/ProjectorProxy.cs`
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
- `src/Filin/tests/QueryHandlerTests.cs`
- `src/Filin/tests/SampleDomain.cs`
- `src/Filin/tests/StateManagerTests.cs`
- `src/Filin/tests/StateMetadataAndStatusTests.cs`
- `src/Filin/tests/StubAppendEventsBlock.cs`
- `src/Filin/tests/StubEventStore.cs`
- `src/Filin/tests/SubscribeStudentToCourseDeciderTests.cs`
- `src/Filin/tests/TestDomain.cs`
- `src/Filin/tests/TypeManifestProviderTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `benchmarks/Filin.Benchmarks/BenchmarkHost.cs` | Mediator |
| `src/Filin.Abstractions/src/Annotations/TypeManifestProviderAttribute.cs` | providerType, TypeManifestProviderAttribute, TypeManifestProviderAttribute.<init>, ProviderType |
| `src/Filin.Abstractions/src/Configuration/ITypeManifestProvider.cs` | Configure, options, ITypeManifestProvider |
| `src/Filin.Abstractions/src/IMediator.cs` | IMediator |
| `src/Filin.Abstractions/src/IWithQueryTags.cs` | GetTags |
| `src/Filin.Abstractions/src/Storage/DataFlow/IAppendEventsBlock.cs` | IAppendEventsBlock |
| `src/Filin/src/CommandHandler.cs` | request, ApplyEventsToState, Dispose |
| `src/Filin/src/Configuration/FilinOptions.cs` | FilinOptions, DeciderProxyTypes, ProjectorProxyTypes |
| `src/Filin/src/Configuration/FilinOptionsProvider.cs` | Configure, options, FilinOptionsProvider |
| `src/Filin/src/HandlersFactory.cs` | CreateCommandHandler, CreateQueryHandler, CreateCommandHandler, key, stateType, ... |
| `src/Filin/src/Internal/DeciderProxy.cs` | TDecider, TCommand, TState, DeciderProxy |
| `src/Filin/src/Internal/IProjectorProxy.cs` | ProjectorId, IProjectorProxy, GetProjectionId, tags, tags, ..., InMemoryOnly |
| `src/Filin/src/Internal/ProjectorProxy.cs` | GetQuery, TProjector, ProjectorId, tags, ProjectorProxy, ..., InMemoryOnly |
| `src/Filin/src/Internal/StateManager.cs` | SaveStateRequest, metadata, _disposable, _loadStateBlock, _bufferBlock, ..., _inMemoryOnly |
| `src/Filin/src/Internal/StateMetadata.cs` | Timestamp, Status, StateMetadata, Position |
| `src/Filin/src/Internal/StateStatus.cs` | Created, Unchanged, Updated, StateStatus |
| `src/Filin/src/Mediator.cs` | Mediator, ExecuteAsync, query, TCommand, cancellationToken, ... |
| `src/Filin/src/QueryHandler.cs` | QueryHandler.<init>, Dispose, stateManager, _stateManager, resp, ... |
| `src/Filin/tests/ActiveCoursesProjectorTests.cs` | ActiveCoursesProjectorTests, Project_InitialCourseCreatedEvent_ShouldInitializeStateWithCourse, CreateSequencedEvent, Project_SubsequentCourseCreatedEvent_ShouldAddCourseToExistingState, payload |
| `src/Filin/tests/CommandHandlerTests.cs` | ExecuteAsync_WhenLoadStateBlockCompleted_ShouldThrowMediatorException, ExecuteAsync_WhenDisposed_ShouldThrowObjectDisposedException, CommandHandlerTests, Dispose_MultipleCalls_ShouldBeIdempotent |
| `src/Filin/tests/FilinOptionsProviderTests.cs` | FilinOptionsProviderTests, Configure_ShouldRegisterProjectorAndDeciderProxyTypes, Configure_WithEmptyManifest_ShouldProduceEmptyMappings, Configure_WithMultipleEntries_ShouldRegisterAllMappings |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | AddFilin_ShouldRegisterRequiredCoreServices, AddTypeManifestAssembly_WithEmptyOrUnattributedAssembly_ShouldNotRegisterProviders, AddTypeManifestAssembly_ShouldRegisterProvidersForAssembly, AddTypeManifestAssembly_WhenCalledTwice_ShouldDeduplicateProviders, FilinServiceCollectionExtensionsTests, ... |
| `src/Filin/tests/HandlersFactoryTests.cs` | CreateFactory, CreateQueryHandler_ShouldCacheAndReturnSameInstance, CreateCommandHandler_ShouldCacheAndReturnSameInstance, Dispose_ShouldReleaseCachedDisposables, CreateCommandHandler_WhenProjectorNotRegistered_ShouldThrowInvalidOperationException, ... |
| `src/Filin/tests/Integration/FilinPostgresIntegrationTests.cs` | Execute_BusinessErrors_ShouldReturnFailuresWithoutAppendingEvents |
| `src/Filin/tests/MediatorTests.cs` | ExecuteAsync_WithExistingState_ShouldAppendEventAndReturnUpdatedState, tags, CreateSequencedEvent, eventType, SendAsync_ValidCommand_ShouldExecuteSuccessfully, ... |
| `src/Filin/tests/ProjectorProxyTests.cs` | Proxy_Properties_ShouldReturnTargetProjectorMetadata, Proxy_QueryAndProjectionId_ShouldDelegateToProjector |
| `src/Filin/tests/QueryHandlerTests.cs` | QueryAsync_WhenDisposed_ShouldThrowObjectDisposedException, QueryHandlerTests, QueryAsync_WhenLoadStateBlockCompleted_ShouldThrowMediatorException, QueryAsync_WhenStateIsNull_ShouldReturnNullWithoutSaving, Dispose_MultipleCalls_ShouldBeIdempotent, ... |
| `src/Filin/tests/SampleDomain.cs` | domainEvent, Project, CourseId, CourseCreated, domainEvent, ... |
| `src/Filin/tests/StateManagerTests.cs` | timestamp, payload, CreateSequencedEvent, ApplyEvent_WithNullState_ShouldProjectInitialStateAndSetCreatedStatus, ApplyEvent_WithExistingState_ShouldUpdateStateAndSetUpdatedStatus, ... |
| `src/Filin/tests/StateMetadataAndStatusTests.cs` | StateMetadata_ShouldInitializeCorrectly, StateMetadataAndStatusTests |
| `src/Filin/tests/StubAppendEventsBlock.cs` | Completion, StubAppendEventsBlock, _inputSingleBlock, _outputBlock, _inputBatchBlock |
| `src/Filin/tests/StubEventStore.cs` | StubEventStore, _lock |
| `src/Filin/tests/SubscribeStudentToCourseDeciderTests.cs` | Decide_ValidSubscription_ShouldProduceEvent, Decide_StudentNotFound_ShouldReturnStudentNotFoundError, Decide_FallbackWithoutState_ShouldReturnCourseNotFound, SubscribeStudentToCourseDeciderTests |
| `src/Filin/tests/TestDomain.cs` | tags, ProjectInitial, DelegateProjectorProxy, TState, tags, ..., InMemoryOnly |
| `src/Filin/tests/TypeManifestProviderTests.cs` | options, DummyTypeManifestProvider, SecondManifestProvider, Configure, FirstManifestProvider |

## Entry Points

- `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs::FilinServiceCollectionExtensionsTests.AddFilin_ShouldRegisterOptionsProvidersAndSerializerKey`

## Connected Communities

- **Filin/tests +5 dirs** (17 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (4 cross-edges)
- **Filin/tests · StartAsync** (2 cross-edges)
- **Filin.EventStore.Postgres/src +11 dirs** (2 cross-edges)
- **Filin/tests +3 dirs · Set** (2 cross-edges)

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
analyze(operation:"communities", id:"community-296")
explore(operation:"context", task:"understand Filin/tests +9 dirs", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin/tests/FilinServiceCollectionExtensionsTests.cs::FilinServiceCollectionExtensionsTests.AddFilin_ShouldRegisterOptionsProvidersAndSerializerKey"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
