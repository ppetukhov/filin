## Summary
Allow a projector to opt out of `IProjectionStore` persistence so its projection lives only in memory and is rebuilt from events when needed.

## Environment
- **Product/Service**: Filin (`Filin.Abstractions`, `Filin.Generators`, `Filin`)
- **Version**: current `main` / next release

## Motivation
Every projector currently persists its projection through `IProjectionStore` (`StateManager` loads from the store and batches saves through `SaveProjectionBlock`). Some projections are cheap to rebuild from events or intentionally ephemeral between process restarts, and persisting them adds unnecessary database reads/writes. There is no per-projector way to turn persistence off while keeping the in-memory `LRUCache` behavior.

## Proposed API
Add an opt-in flag to `[Projector]` and expose it as a generated static abstract member on `IProjector<TState>` (mirroring `ProjectorId`):

```csharp
[Projector("Orders", InMemoryOnly = true)]
public sealed partial class OrdersProjector : IProjector<OrdersState>;
```

```csharp
public interface IProjector<TState> where TState : notnull
{
    static abstract ProjectorId ProjectorId { get; }

    static abstract bool InMemoryOnly { get; }
    // ...
}

public sealed class ProjectorAttribute(string name, uint version) : Attribute
{
    /// <summary>Gets or sets whether the projection is not persisted in IProjectionStore.</summary>
    public bool InMemoryOnly { get; set; } = false;
}
```

The source generator emits the member alongside `ProjectorId`:

```csharp
static public global::Filin.ProjectorId ProjectorId { get; } = "orders";
static public bool InMemoryOnly { get; } = true; // false when the attribute argument is omitted
```

## Expected Behavior
- When `InMemoryOnly` is `false` (default), behavior is unchanged.
- When `InMemoryOnly` is `true` for a projector:
  - `StateManager` never calls `IProjectionStore.LoadAsync`; a cache miss starts from the beginning of the event stream.
  - Projections are not sent to `SaveProjectionBlock` / `IProjectionStore.SaveAsync`; the update is still stored in the in-memory `LRUCache` and reused between requests.
  - Core `ClearAsync` is not called (the core does not call it today); existing rows in `ProjectionStore` for that projector are ignored, not deleted.
  - `ProjectorProxy<TProjector, TState>` forwards `TProjector.InMemoryOnly` via `IProjectorProxy<TState>.InMemoryOnly`.
- `ProjectionStore.AdoNet` and `SaveProjectionBlock` are unchanged.
- If every registered projector is `InMemoryOnly`, the application runs without `AddProjectionStoreAdoNet()` / a database connection (`IProjectionStore` is optional in the core host).

## Acceptance Criteria
- [ ] `ProjectorAttribute.InMemoryOnly` defaults to `false`.
- [ ] `IProjector<TState>.InMemoryOnly` is a `static abstract bool` property.
- [ ] Generator emits `static public bool InMemoryOnly { get; }` like `ProjectorId` (`true` for `InMemoryOnly = true`, otherwise `false`).
- [ ] `StateManager` skips `LoadAsync` and save calls for in-memory projectors while still caching in `LRUCache`.
- [ ] Unit tests cover generator output, proxy forwarding, state loading/caching without store calls, and running without `IProjectionStore`.
- [ ] Existing verified generator snapshots are updated; manual `IProjector` stubs in tests implement the new member.
- [ ] English and Russian docs (`docs/en`, `docs/ru`, package READMEs) describe `InMemoryOnly`, its behavior, and that `AddProjectionStoreAdoNet()` may be omitted when all projectors are in-memory.
- [ ] Update repository skills (`.github/skills/` and `.opencode/skills/`, including relevant Gortex community skills and Filin-specific skills) so their symbol/file maps and guidance reflect `ProjectorAttribute.InMemoryOnly`, `IProjector<TState>.InMemoryOnly`, the generated `InMemoryOnly` member, and the `StateManager` skip-persistence behavior.

## Impact
**Medium** — Adds per-projector control to avoid unnecessary `ProjectionStore` I/O for derived or restart-ephemeral projections without changing default behavior. Requires updating manually written `IProjector<TState>` implementations (e.g. test stubs); source-generated projectors need no changes.

## Additional Context
Design decisions from the discussion:
- Scope: per projection type / projector, not a global store switch.
- Enforcement only in core `Filin` (`StateManager`); `ProjectionStore.AdoNet` stays unchanged.
- In-memory caching remains enabled for `InMemoryOnly` projectors.
- `ClearAsync` is not invoked by the core; no special handling is added.
- Naming: `InMemoryOnly` was chosen over `Persistent = false`, `Ephemeral`, `Transient`, or `NoCache` because the projection is still cached in memory and only `IProjectionStore` persistence is skipped.
- Repository skills under `.github/skills/` and `.opencode/skills/` must be refreshed alongside code/docs to stay in sync with the new projector API and generated members.
