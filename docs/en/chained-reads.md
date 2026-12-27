# Chained Reads

[English](chained-reads.md) | [Русский](../ru/chained-reads.md)

A **chained read** lets a command derive additional query tags from state that was read earlier in the same attempt. A single command can therefore load several independent entity streams, combine their decision state, and still append with one atomic optimistic-concurrency condition covering every query it read.

Filin implements chained reads as a first-class projection composition:

- each read is an independent **stage** with its own ordinary `IProjector<TStageState>`;
- a **chain descriptor** implements `IChainedProjector<TCompositeState>` and declares how stages and tag sources are connected;
- the source generator emits the descriptor implementation, stage query builders and type-manifest registration;
- `StateManager` executes the stages to a fixed point and composes the nullable stage states;
- `CommandHandler` appends with the union of all accumulated queries and the first-read checkpoint.

Non-chained projectors, commands and queries keep their existing behavior.

## Glossary

- **Chained read** — a command or query whose later query tags are derived from state read earlier in the same attempt.
- **Stage** — one independent read with its own stage projector `IProjector<TStageState>` and its own ordered event stream and state. Stage identifiers are contiguous `1..N` in declaration order.
- **Stage state** — state projected for one stage from only that stage's buffered events, in ascending `EventPosition` order.
- **Composite state** — the command/decider `TState` composed of nullable stage states, for example `RenewLoanState { CopyLoanState? Copy; MemberStatusState? Member; ReserveBookState? Book; }`.
- **Chain descriptor** — a `partial` class or struct implementing `IChainedProjector<TState>` and annotated with `[ChainedProjector]`, `[ChainStage]` and `[ChainStageTag]`. Users write the attributes and stage projectors; the generator emits the descriptor members.
- **Fan-out** — a stage tag derived from a collection property of an earlier stage's state. One stage still owns one state; the query fans out to one query item per collection value and all matching events are folded into that single stage state.
- **High watermark / checkpoint** — the position of the last event in the whole event store at the time of a snapshot read, regardless of query matches. It is captured from the first read of a command attempt. An empty store reports the default position (`0`).
- **Accumulated query** — the union of all query items read during one load attempt (for a command attempt, all stages). It is used as `AppendCondition.FailIfEventsMatch`.
- **Fixed point** — the chain stops when a full pass over all stages produces no new query items.

## Declaring a chained read

### Stage projectors

Every stage is an ordinary projector: an accessible, non-generic class or struct implementing `IProjector<TStageState>` with `[Projector]`, its own `[QueryEventTypes]`, `[QueryTagParameters]` and optional `[QueryTags]`, and the static `Project` overloads. The stage projector owns the query definition and the event types of that stage; it remains subject to the regular projector rules (`FILIN203`, `FILIN204`, `FILIN205`, `FILIN401`, `FILIN403`, `FILIN404`, `FILIN501`, `FILIN502`).

### Composite state

The composite state type must be an accessible, non-abstract, non-static class (including a record class) with a public parameterless constructor. Struct and record struct composite states are rejected by `FILIN206`: the nullable composite-state fallback (`Decide(command)` only when the whole composite state is `null`) and runtime `TState?` reflection semantics require a reference type. Each `[ChainStage]` maps to a distinct public readable and settable (typically `init`) property whose type matches the stage state type; nullable stage states are allowed. In v1 the composite state is only kept in memory during the load attempt.

### Chain descriptor attributes

| Attribute | Arguments | Purpose |
| --- | --- | --- |
| `[ChainedProjector]` | `string name, uint version = 0` | Declares a chain descriptor and its generated `ProjectorId` (`Name` or `Name@Version`). The attribute exposes `Name` and `Version` only; it has no `InMemoryOnly` property because a chained descriptor is always in-memory only. |
| `[ChainStage]` | `int stage, Type projectorType, string stateProperty` | Maps the one-based stage identifier to a stage projector type and the composite state property receiving that stage state. Repeat once per stage; stage identifiers must be contiguous `1..N` in declaration order. |
| `[ChainStageTag]` | `int stage, string tagParameter` plus optional `FromStage`, `FromState`, `From` | Supplies the value for one tag parameter declared by the stage projector. Repeat once for every tag parameter of every stage. |

The descriptor must implement `IChainedProjector<TState>` and be declared `partial` so the generator can add the generated members. The interfaces are:

- `IChainedProjector<TState> : IProjector<TState>` — marker contract; it inherits all static abstract members (`ProjectorId`, `InMemoryOnly`, `GetQuery`, `GetProjectionId`, `Project`).

### Stage tag sources

Each `[ChainStageTag]` has exactly one of two source kinds:

- **Command-sourced** — omit `FromStage`. The tag value is read from the command tags under the parameter name, or under another command tag name when `From = "name"` is specified. Command-sourced stages form the root queries of the chain.
- **State-derived** — specify `FromStage` and `FromState`. The value is read from a public readable property on the state of an earlier declared stage (`FromStage` must refer to a stage with a smaller identifier). `From` cannot be combined with `FromStage` or `FromState`, and `FromState` cannot be used without `FromStage`.

Derived property rules:

- A nullable scalar (`Nullable<T>`), reference scalar or `string` is skipped when it is `null`: any stage query item whose tag parameters depend on that missing value is omitted instead of broadening the query, while independent query items not using that tag parameter are still emitted. The resulting stage query is empty only when no items remain.
- Scalars are formatted with string interpolation, matching generated tag interpolation (`$"{value}"`).
- Supported collection types are one-dimensional arrays and types implementing `IEnumerable<T>` (for example `List<T>` and `ImmutableArray<T>`), including collections of nullable or reference elements. Strings are scalars, not collections. Nested collections, dictionaries, interfaces, delegates, `object`, generic scalar types and type parameters are rejected.
- Collection fan-out is allowed only in stage query items that declare a single tag parameter. A stage query item with multiple tag parameters combined with a collection source is rejected by `FILIN207`.
- Null or empty collections omit the query items that depend on that source (or produce no fan-out items); null elements are skipped in fan-out. Independent items that do not depend on the missing collection are still emitted, and the query is empty when no items remain.
- Every tag parameter declared by the stage projector's `[QueryTagParameters]` must have exactly one source. Unknown stages, unknown tag parameters, invalid tag names, unsupported property types and invalid combinations are reported by `FILIN207`.
- A derived stage returns an empty query when the composite `state` argument is `null` and is not read yet. When the composite state exists but its source stage state has not produced a state yet, or a nullable scalar source is null (or a collection source is empty), only the affected query items are omitted; the stage is read if independent items remain, and can become active in a later fixed-point pass after its source stage produces new state.

Two stages must not declare the same event type, and a wildcard stage (`[QueryEventTypes]` with an empty event list) must be the only stage; otherwise `FILIN208` is reported. There is no implicit precedence between stages.

### Generated members

For a valid descriptor the generator emits chain members in a generated source (alongside `ProjectorId` and `InMemoryOnly`):

- `public const int ChainStageCount = N;`
- `public static DcbQuery GetQuery(Tags tags)` — union of the command-sourced root stage queries.
- `public static ProjectionId GetProjectionId(Tags tags)` — projection identity derived from command-sourced `[ChainStageTag]` parameters (`From` name or tag parameter name as the source prefix). Missing required command tags throw `ArgumentException` with `Data["TagParameter"]` and `Data["Tags"]`.
- `public static DcbQuery GetStageQuery(int stage, Tags commandTags, TState? state)` — builds the current query for a one-based stage. Out-of-range stage identifiers throw `ArgumentOutOfRangeException`. Command-sourced stages ignore `state` and resolve command tags (missing tags throw the same `ArgumentException` with `Data["TagParameter"]` and `Data["Tags"]`). A derived stage returns an empty query when the composite `state` argument is null. When `state` is not null but the referenced source stage state is null, a nullable scalar is null or a collection is empty, only the affected query items are omitted: independent items not using the missing tag parameter are still emitted, and the query is empty when no items remain. Generated items never drop a required tag or become broader than the stage projector query definition.
- `public static TState Project(DcbEventSequenced domainEvent)` and `public static TState Project(DcbEventSequenced domainEvent, TState state)` — dispatch each event by its declared event type to the owning stage projector and compose the composite state. An event type not owned by any stage throws `MediatorException`.
- `static IChainedProjector<TState>.InMemoryOnly => true` — a chained descriptor is always in-memory only. There is no public `InMemoryOnly` option on `[ChainedProjector]`.

The descriptor is registered in the generated type manifest under the composite state type (`ProjectorTypes`) and projector identifier (`ProjectionTypes`), so registration works through `AddTypeManifestAssembly` like any other projector. Register the assembly that contains the descriptor.

### Example: Library Loans

The LibraryLoans playground renews a loan knowing only the copy barcode. Stage 1 reads copy loan state from the command's `copy` tag; stages 2 and 3 derive the borrower and book identifiers from `CopyLoanState`:

```csharp
public sealed partial record RenewLoan(
    [EventTag("copy")] CopyId CopyId,
    DateTimeOffset Now,
    int Days) : ICommand<RenewLoanState>;

public sealed record RenewLoanState
{
    public CopyLoanState? Copy { get; init; }
    public MemberStatusState? Member { get; init; }
    public ReserveBookState? Book { get; init; }
}

[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
[ChainStage(3, typeof(ReserveBookStateProjector), nameof(RenewLoanState.Book))]
[ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
```

Full example code and API details are in [LibraryLoans](examples/LibraryLoans.md).

## Runtime behavior

### Fixed-point loading loop

`StateManager.LoadStateAsync` detects a chained projector through `IChainedProjectorProxy<TState>` and delegates to the chain runtime. A load attempt proceeds as follows:

1. Start with empty stage buffers and empty accumulated queries.
2. Compose the current composite state from the non-null stage states (`null` when every stage is empty).
3. For each stage, call `GetStageQuery(stage, commandTags, compositeState)` and union the result with that stage's accumulated query.
4. If no stage's accumulated query changed, the fixed point is reached and loading finishes.
5. If another pass is still needed after 32 expansion iterations, throw `MediatorException("Chained read exceeded the maximum stage limit of 32.")`. The limit (`ChainStateLoader.MaxChainStages = 32`) bounds passes over expanding stages, not the number of declared stages.
6. For every stage whose accumulated query changed, union it into the attempt-wide accumulated query and call `IEventStore.ReadWithCheckpointAsync(accumulatedStageQuery, default, cancellationToken)`. Reads always start from the default position; earlier positions are deduplicated per stage rather than skipped with `after`.
7. For commands (conflict-aware loads), capture the `Checkpoint` of the first read of the attempt as the high watermark. On every subsequent read, if any returned event has `Position > highWatermark`, abort the chain immediately as an early conflict (no composite state, no decider, no append).
8. Merge returned events into the stage buffer, ignore positions already buffered for that stage, and if any new event was added, reproject the stage state from its complete buffer in ascending `EventPosition` order.
9. Compose the final composite state and return it with the accumulated query and high watermark.

### Stage buffers and derived tag changes

Each stage keeps a monotonic buffer of events keyed by `EventPosition` and ordered ascending. Duplicate positions within a stage are ignored even if several query items return the same event. When derived tags change, the stage is re-read with the union of its old and new query items from the start of the log, new events are merged into the buffer and deduplicated, and the stage state is reprojected from its full ordered buffer. Different stages keep independent event sets and streams; cross-stage event interleaving does not matter.

The accumulated query only grows: query items are never dropped when a derived tag value changes or disappears. `DcbQuery` normalizes and deduplicates query items during the union.

### Composite state and decider fallback

A stage that has not matched any event has no state (`null`). If every stage has no state, the composite state is `null` and the existing decider fallback runs `Decide(command)`. As soon as any stage has state, the composite state is constructed with the non-null stage states and `Decide(command, state)` is called; the decider handles missing sub-states through the nullable properties.

### Checkpoint, early conflicts and retries

For commands:

- `ReadWithCheckpointAsync` returns materialized events and the store checkpoint from one consistent snapshot. The checkpoint is the position of the last event in the whole store at that snapshot regardless of query matches; an empty store returns the default position.
- The first read of the attempt defines the high watermark used for both early conflict detection and the append condition.
- A later read that observes any event with `Position > highWatermark` means the boundary changed after the snapshot the chain started from. The load returns `IsChainConflict = true` with no state. `CommandHandler` skips the decider and append, increments the conflict counter and retries the whole command with fresh stage buffers and a new first read. The existing bounded conflict limit applies (`MAX_CONFLICTS_COUNT = 10`); exceeding it throws `MediatorException("Too many conflicts")`. Early and append conflicts share this counter.
- If no early conflict occurs, `CommandHandler` appends with `AppendCondition(FailIfEventsMatch: accumulatedQuery, After: highWatermark)` for both single-event and multi-event appends. If an event matching any accumulated query item is appended after the high watermark before the append executes, the event store reports a conflict and the command retries through the same bounded loop.
- Non-chained commands keep using `GetQuery(tags)` and the metadata position of the last matching event.

### Chained queries

`IQuery<TProjection>` gets chained loading automatically through `StateManager`. Queries do not capture a high watermark, do not detect early conflicts, and never append; `HighWatermark` is `null`. The returned composite state is `null` when no stage matched events. Query metadata position is the latest event position among the loaded stage buffers.

### Caching and persistence

For chained projectors the safe v1 cache/snapshot policy is used:

- The chain path lives in `StateManager.LoadStateAsync` and bypasses `LRUCache` and `IProjectionStore`.
- Composite chain state is never saved to or loaded from `IProjectionStore`; stage projector snapshots are not used either, because stage events are always read from the event store through `ReadWithCheckpointAsync`.
- A chained descriptor is always `InMemoryOnly = true` in its generated contract. Users do not and cannot set `InMemoryOnly` on `[ChainedProjector]`.
- A stage projector may still set `[Projector(..., InMemoryOnly = true)]` for its own non-chain uses; that setting does not change chain runtime behavior.
- `IProjectionStore` can be omitted only when every regular projector is `InMemoryOnly` or unused; other persisted projectors still require it.

## Event store contract

### IEventStore.ReadWithCheckpointAsync and ReadResult

```csharp
public readonly record struct ReadResult(
    IReadOnlyList<DcbEventSequenced> Events,
    EventPosition Checkpoint);

public interface IEventStore
{
    Task<ReadResult> ReadWithCheckpointAsync(
        DcbQuery query,
        EventPosition after,
        CancellationToken cancellationToken);
}
```

`ReadWithCheckpointAsync` materializes the matching events for `after` and returns the global store checkpoint from the same consistent snapshot. Existing `ReadAsync`, `Subscribe` and append semantics are unchanged. Custom event-store implementations must implement the new interface member.

### PostgreSQL implementation

`Filin.EventStore.Postgres` implements `ReadWithCheckpointAsync` in a single statement using the `dcb_read_events_with_checkpoint` SQL function:

- the filtering overload accepts `p_after_position` and `VARIADIC p_query dcb_query_item[]`;
- the blind overload accepts only `p_after_position` for non-filtered scans;
- events and the checkpoint are read from one statement snapshot;
- a query with no matches returns a single row with null event columns and the current global head, so callers still receive the store checkpoint;
- an empty store returns the default checkpoint;
- the function is present in both the packaged `PostgreSQL-EventStore.sql` script and `postgres/init/11_init_event_store.sql`.

## Analyzer rules

Chained reads update existing projector rules and add three diagnostics. See [Analyzer Rules](analyzer-rules.md) for full messages, severities and examples.

- `FILIN203` — an `IChainedProjector<TState>` descriptor requires `[ChainedProjector]`; a regular `IProjector<TState>` requires `[Projector]`.
- `FILIN204` — `[ChainedProjector]` requires `IChainedProjector<TState>`; `[Projector]` requires `IProjector<TState>`.
- `FILIN205` — projector name validation applies to both `[Projector]` and `[ChainedProjector]`.
- `FILIN206` — invalid chained projector declaration: interface, contiguous stages `1..N`, stage projector contracts, composite state reference class (not struct) with public parameterless constructor and matching public settable properties.
- `FILIN207` — invalid chain stage tag source: missing or duplicate tag source, unknown stage or parameter, invalid `From`/`FromStage`/`FromState` combination, unsupported property type, or collection fan-out in a multi-parameter query item.
- `FILIN208` — two stages declare the same event type, or a wildcard stage coexists with any other stage.
- `FILIN404` — a chained descriptor is exempt from `[QueryEventTypes]` because its stage projectors declare event types; stage projectors remain subject to the rule.
- `FILIN401` and `FILIN403` — validate `[QueryTagParameters]`/`[QueryTags]` against `[QueryEventTypes]` on each stage projector; chain tag sources are validated by `FILIN207`.
- `FILIN501` — command `[EventTag]` values are consumed only by command-sourced `[ChainStageTag]` entries; tags derived from earlier stage state do not require a command tag, while unused command tags are still reported.

## Decisions and resolved decision gates

The approved design gates were resolved as follows and are implemented in the code and rules above:

| Decision | Resolution |
| --- | --- |
| Public API | Use the names and signatures from Issue #66 as written: `IChainedProjector<TState>`, `ChainedProjectorAttribute(name, version)`, `ChainStageAttribute(stage, projectorType, stateProperty)`, `ChainStageTagAttribute(stage, tagParameter)` with `FromStage`, `FromState`, `From`, `ReadResult(Events, Checkpoint)` and `IEventStore.ReadWithCheckpointAsync(query, after, cancellationToken)`. |
| `InMemoryOnly` on chained descriptors | `ChainedProjectorAttribute` exposes `Name` and `Version` only. Generated `IChainedProjector<TState>.InMemoryOnly` is `true` in v1, so no public attribute option is required or allowed. |
| Diagnostic IDs | `FILIN206` invalid chained projector declaration, `FILIN207` invalid chain stage tag source, `FILIN208` duplicate event type across chain stages. All are `Design` / `Warning` and are tracked in `AnalyzerReleases.Unshipped.md` with EN/RU resources. |
| Stage identifiers | Stage identifiers are contiguous `1..N` in attribute declaration order; violations are `FILIN206`. |
| Duplicate event ownership | An event type declared by multiple stages is `FILIN208`; a wildcard stage must be the only stage. There is no implicit precedence. |
| Collection fan-out in v1 | Collection fan-out is allowed only in query items with a single tag parameter; multi-parameter fan-out is rejected by `FILIN207`. |
| Fixed point and buffers | The chain stops when no new query items appear. Per-stage buffers are monotonic, ordered by `EventPosition`, and duplicate positions are ignored within a stage. The accumulated query union only grows and never drops read items. |
| Stage limit | 32 expansion iterations (`ChainStateLoader.MaxChainStages = 32`); exceeding it throws `MediatorException` with a message mentioning the limit of 32. |
| Cache/snapshot policy | Safe v1 default: chain loading lives in `StateManager.LoadStateAsync`, bypasses `LRUCache` and `IProjectionStore`, composite chain state is not persisted, and no public `InMemoryOnly` requirement is added to chained projectors. |
| Conflict handling | The first-read checkpoint is the high watermark; later reads seeing `Position > highWatermark` raise an early conflict without decider or append and retry through the existing bounded conflict loop (max 10 conflicts, `MediatorException("Too many conflicts")`). The effective append condition is the accumulated query union with `After = highWatermark`. |
| Missing stage state | Composite stage properties are nullable and the composite state must be an accessible non-abstract class or record class (struct/record struct composites are rejected by `FILIN206`). `Decide(command)` runs only when the whole composite state is `null`; otherwise `Decide(command, state)` receives the composite and handles null sub-states. When the composite state exists but a source stage state or nullable scalar is null (or a collection is empty), `GetStageQuery` omits only the affected query items (possibly returning an empty query) and keeps independent items. |
| Generated runtime helper | Descriptors emit `public const int ChainStageCount` and `public static DcbQuery GetStageQuery(int stage, Tags commandTags, TState? state)`; runtime reflects `[ChainStage]`/`[ChainStageTag]` metadata and stage projector `Project` methods without extra public Abstractions contracts. |
| `IQuery<T>` chains | Chained queries use the same `StateManager` loading path without high-watermark conflict checks or append conditions. |
| Docs and knowledge parity | English and Russian docs, analyzer rules, package READMEs, `AGENTS.md` and repository skills are updated together; the LibraryLoans example is the reference chained-read implementation. |

## Limitations

- **No chain persistence or snapshotting.** Every chained load replays its stage events from the event log; composite and stage chain snapshots are not cached or persisted. This favors correctness and simple invalidation over read cost.
- **Re-reads start from the beginning.** When a stage's accumulated query grows, the stage is re-read from the default position and merged/deduplicated with its buffer; incremental reads from the previous buffered maximum are not used in v1.
- **One state per stage for fan-out.** A fan-out stage folds all matching events for all fan-out tag values into one stage state in global position order. Multi-parameter collection fan-out combinations are not supported in v1.
- **No duplicate event ownership.** Each event type must belong to exactly one stage, and a wildcard stage cannot coexist with other stages.
- **Fixed-point cap.** A chain that keeps deriving new query items is stopped after 32 expansion iterations with `MediatorException`. This cap is an iteration limit, not a limit on the number of declared stages.
- **Composite state must be a reference class.** The composite state type must be an accessible non-abstract class/record class with a public parameterless constructor; struct and record struct composites are rejected by `FILIN206` because the null-state fallback and runtime nullable `TState?` semantics require a reference type.
- **Supported derived value types.** Derived tag values come from public readable properties on earlier stage states and are limited to supported scalar/nullable/string values and one-dimensional `IEnumerable<T>`/array collections. Nested collections, dictionaries, interfaces, delegates, `object`, generic scalar types and type parameters are rejected.
- **Forward references are not allowed.** `FromStage` must reference an earlier declared stage; derived tags cannot read from a later stage or from the composite state directly.
- **No additional public contracts for runtime metadata.** Stage metadata is reflected from attributes and generated helpers; custom non-generated descriptors that fake `IChainedProjector<TState>` must expose a compatible `GetStageQuery(int, Tags, TState?)`, `[ChainStage]`/`[ChainStageTag]` attributes, public parameterless composite state construction and stage projector `Project` methods (generated descriptors also emit `ChainStageCount`).
- **Early conflict is limited to observed events.** A command attempt only sees the events returned by its stage reads; concurrent events matching the accumulated query are also caught by the append condition at append time.
