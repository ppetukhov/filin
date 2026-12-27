# Chained Reads — Decision-Gate Record (Issue #66 / T8 #75)

Part of #66. This record captures the approved chained-reads design and the final resolutions of every decision gate for documentation and repository knowledge. The user-facing guide lives in `docs/en/chained-reads.md` and `docs/ru/chained-reads.md`.

## Summary

Chained reads let a command or query derive additional query tags from state read earlier in the same attempt. Each read is an independent stage with its own ordinary `IProjector<TStageState>`; a `[ChainedProjector]` descriptor composes stages into a composite state, `StateManager` executes stages to a fixed point using checkpoint reads, and `CommandHandler` appends with the accumulated query union and the first-read checkpoint. `playground/LibraryLoans` (`RenewLoan(CopyId, Now, Days)`) is the reference implementation.

## Resolved Decision Gates

| Gate | Final resolution |
| --- | --- |
| Public API names/signatures | Use Issue #66 as written: `IChainedProjector<TState> : IProjector<TState>`, `ChainedProjectorAttribute(string name, uint version = 0)` exposing `Name`/`Version` only, `ChainStageAttribute(int stage, Type projectorType, string stateProperty)`, `ChainStageTagAttribute(int stage, string tagParameter)` with `FromStage`, `FromState`, `From`, `ReadResult(IReadOnlyList<DcbEventSequenced> Events, EventPosition Checkpoint)` and `IEventStore.ReadWithCheckpointAsync(DcbQuery query, EventPosition after, CancellationToken cancellationToken)`. New public API is tracked in `PublicAPI.Unshipped.txt`. |
| `InMemoryOnly` on chained descriptors | No public property on `ChainedProjectorAttribute`. Generated `IChainedProjector<TState>.InMemoryOnly` is `true` in v1; composite and stage chain state are never persisted or cached. |
| Diagnostic IDs | `FILIN206` invalid chained projector declaration, `FILIN207` invalid chain stage tag source, `FILIN208` duplicate event type across chain stages. All are `Design`/`Warning`, localized in EN/RU resources and tracked in `AnalyzerReleases.Unshipped.md`. `FILIN208` is the additional free `2xx` ID allowed for duplicate event-type ownership. |
| Stage identifiers | Contiguous `1..N` in attribute declaration order; violations are `FILIN206`. |
| Duplicate event ownership | An event type declared by multiple stages is `FILIN208`; a wildcard stage with an empty `[QueryEventTypes]` must be the only stage. No implicit precedence is defined. |
| Collection fan-out in v1 | Collection fan-out is allowed only in stage query items with a single tag parameter. Multi-parameter fan-out combinations are rejected by `FILIN207`. A fan-out stage still owns one state per stage; all matching events fold into that state in global position order. |
| Fixed point and buffers | The fixed-point loop stops when a full pass over all stages adds no new query items. Per-stage buffers are monotonic, ordered by `EventPosition`, and duplicate positions are ignored within a stage. When a stage's accumulated query grows, the stage is re-read from the default position, merged/deduplicated and reprojected from its full ordered buffer. The accumulated query union only grows and never drops read items. |
| Stage limit | 32 expansion iterations (`ChainStateLoader.MaxChainStages = 32`). Exceeding it throws `MediatorException` mentioning the maximum stage limit of 32. The limit bounds expansion passes, not declared stages. |
| Cache/snapshot policy | Safe v1 default: chain loading lives in `StateManager.LoadStateAsync`, bypasses `LRUCache` and `IProjectionStore`, composite chain state is not persisted, and no public `InMemoryOnly` requirement is added for chained projectors. Stage projector `InMemoryOnly` settings remain independent and do not alter chain loading. |
| Conflict handling | The first `ReadWithCheckpointAsync` of a command attempt defines `highWatermark = Checkpoint`. Any later read returning an event with `Position > highWatermark` aborts the chain as an early conflict (`IsChainConflict = true`, no state), skips decider and append, and retries through the existing bounded conflict loop (`MAX_CONFLICTS_COUNT = 10`, `MediatorException("Too many conflicts")`) with fresh stage buffers and a new first read. Early and append conflicts share the counter. |
| Effective append condition | Chained commands append with `AppendCondition(FailIfEventsMatch: accumulatedQuery, After: highWatermark)` for single- and multi-event appends. Non-chained commands keep `GetQuery(tags)` and metadata position. |
| Missing stage state | Composite stage properties are nullable and the composite state must be an accessible non-abstract class or record class with a public parameterless constructor (struct/record struct composites are rejected by `FILIN206`, because the null-composite fallback and nullable `TState?` runtime semantics require a reference type). `Decide(command)` is used only when the whole composite state is null; otherwise `Decide(command, state)` receives the composite and handles null sub-states. |
| Derived stage query omission | `GetStageQuery` returns an empty query when the composite state argument is null. When the composite state exists but a source stage state or nullable scalar is null (or a collection is empty), only query items affected by the missing value are omitted; independent items stay emitted and the query is empty when no items remain. Generated items never drop a required tag or become broader than the stage projector query definition. |
| Generated runtime surface | The descriptor emits `public const int ChainStageCount = N` and `public static DcbQuery GetStageQuery(int stage, Tags commandTags, TState? state)` (1-based stage, out-of-range throws `ArgumentOutOfRangeException`), plus `GetQuery`, `GetProjectionId`, stage-dispatched `Project`, `InMemoryOnly => true` and manifest registration under the composite state type. Runtime reflects `[ChainStage]`/`[ChainStageTag]` attributes and stage projector `Project` methods; no extra public Abstractions contracts are added. |
| `IQuery<T>` chains | Chained queries load automatically through `StateManager` with no high-watermark conflict check and no append condition; metadata position is the latest loaded stage event position. |
| Checkpoint read SQL | `Filin.EventStore.Postgres` implements `ReadWithCheckpointAsync` through `dcb_read_events_with_checkpoint` (filtering variadic overload and blind overload) from one statement snapshot; no-match queries return the current global head and an empty store returns the default checkpoint. Packaged `PostgreSQL-EventStore.sql` and `postgres/init/11_init_event_store.sql` stay in sync. |
| Documentation and knowledge parity | EN/RU chained-reads guide, architecture and analyzer rules, LibraryLoans/playground/package READMEs, `AGENTS.md`, `.opencode/skills` (including `filin-analyzer`) and `.github/skills` are synchronized with the final implemented behavior. |

## Documented Scope

- `docs/en/chained-reads.md` and `docs/ru/chained-reads.md`: glossary, attributes/API, generated members, `GetStageQuery` semantics, runtime fixed-point algorithm, buffers/reprojection, checkpoint and early conflicts, append conditions, chained queries, cache/persistence policy, event store contract, analyzer rules, resolved decision gates and limitations.
- `docs/en/architecture.md` and `docs/ru/architecture.md`: chained concepts, chained command lifecycle sequence diagram, query-chain note, persistence and consistency trade-offs.
- `docs/en/analyzer-rules.md` and `docs/ru/analyzer-rules.md`: updated `FILIN203`/`FILIN204`/`FILIN205`/`FILIN401`/`FILIN403`/`FILIN404`/`FILIN501` and new `FILIN206`/`FILIN207`/`FILIN208` with cross-links to the chained-reads guide.
- `docs/en|ru/examples/LibraryLoans.md` and examples READMEs: true chained `RenewLoan(CopyId, Now, Days)`, three-stage chain descriptor, composite `RenewLoanState`, updated decider and endpoint/DTO behavior.
- Package READMEs (`Filin.Abstractions`, `Filin`, `Filin.EventStore.Postgres` EN/RU) and `playground/Playground.Web/README.md` (owned by playground).
- `AGENTS.md`, `.opencode/skills/filin-analyzer/SKILL.md` and relevant `.github/skills/gortex-*/SKILL.md` sections describing chain contracts, generator/analyzer rules, checkpoint API, runtime invariants and LibraryLoans usage.

## Limitations

- No chain persistence or snapshotting; every chained load replays stage events from the event log.
- Re-reads start from the default position when a stage's accumulated query grows; no incremental read from the buffered maximum.
- Collection fan-out is limited to single-tag-parameter query items; nested collections, dictionaries, interfaces, delegates, `object`, generic scalar types and type parameters are rejected as `FromState` values.
- Each event type belongs to exactly one stage; wildcard stages cannot coexist with other stages.
- `FromStage` must reference an earlier declared stage; no forward references.
- Early conflict detection only observes events returned by stage reads; concurrent events matching the accumulated query are also caught by the append condition.
