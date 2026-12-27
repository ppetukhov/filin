---
name: gortex-src-configuration-5-dirs
description: "Work in the src/Configuration +5 dirs area — 88 symbols across 12 files (81% cohesion)"
---

# src/Configuration +5 dirs

88 symbols | 12 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `src/Common/AdoNet/AdoNetInvariants.cs`
- `src/Common/AdoNet/DbConnectionFactory.cs`
- `src/Filin.Abstractions/src/Storage/IProjectionStore.cs`
- `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs`
- `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptions.cs`
- `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsConnectionNameValidator.cs`
- `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsProvider.cs`
- `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/FilinProjectionStoreServiceCollectionExtensionsTests.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsProviderTests.cs`
- `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsTests.cs`
- `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Common/AdoNet/AdoNetInvariants.cs` | InvariantNameMySqlConnector, AdoNetInvariants, Invariants, InvariantNameSqlLite, InvariantNamePostgreSql, ... |
| `src/Common/AdoNet/DbConnectionFactory.cs` | GetFactory, invariantName, DbConnectionFactory, Factory, FactoryAssemblyQualifiedNameKey, ... |
| `src/Filin.Abstractions/src/Storage/IProjectionStore.cs` | IProjectionStore |
| `src/Filin.Abstractions/src/Storage/IStorageSerializer.cs` | IStorageSerializer |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptions.cs` | ProjectionTypes, value, Validate, SerializerKey, validationContext, ... |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsConnectionNameValidator.cs` | Validate, ProjectionStoreAdoNetOptionsConnectionNameValidator, name, options |
| `src/Filin.ProjectionStore.AdoNet/src/Configuration/ProjectionStoreAdoNetOptionsProvider.cs` | name, PostConfigure, ProjectionStoreAdoNetOptionsProvider, options |
| `src/Filin.ProjectionStore.AdoNet/src/ProjectionStore.cs` | _currentOperationalQueries, ProjectionStore, _upsertBatchQueries, _logger, _serializer, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/FilinProjectionStoreServiceCollectionExtensionsTests.cs` | AddProjectionStoreAdoNet_WithSerializerKey_ResolvesKeyedSerializer, AddProjectionStoreAdoNet_BindsConfigurationAndAppliesConfigureAction, AddProjectionStoreAdoNet_WhenDataSourceIsMissing_ThrowsOptionsValidationException, AddProjectionStoreAdoNet_ShouldRegisterServicesAndSingletonStore, FilinProjectionStoreServiceCollectionExtensionsTests, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsProviderTests.cs` | PostConfigure_WhenDataSourceAlreadyConfigured_KeepsIt, PostConfigure_WhenConnectionNameConfigured_UsesNamedConnectionString, PostConfigure_WhenSerializerIsNotRegistered_Throws, PostConfigure_ShouldFallbackToDefaultStorageSerializer_WhenSerializerKeyIsNull, ProjectionStoreAdoNetOptionsProviderTests, ... |
| `src/Filin.ProjectionStore.AdoNet/tests/ProjectionStoreAdoNetOptionsTests.cs` | ProjectionStoreAdoNetOptionsTests, ConnectionNameValidator_WhenConnectionNameIsNotConfigured_ReturnsSuccess, ConnectionNameValidator_WhenOptionsNull_ThrowsArgumentNullException, IsValidInvariant_WhenInvalidInvariant_ShouldReturnValidationError, ConnectionNameValidator_WhenConnectionNameNotFound_ShouldReturnFail, ... |
| `src/Filin/tests/FilinServiceCollectionExtensionsTests.cs` | AddFilin_WhenCalledTwice_ShouldNotDuplicateRegistrations, AddFilin_ShouldPreserveCustomStorageSerializer |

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
analyze(operation:"communities", id:"community-277")
explore(operation:"context", task:"understand src/Configuration +5 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
