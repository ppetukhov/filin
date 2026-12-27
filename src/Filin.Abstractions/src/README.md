# Filin.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.ru.md)

## About

`Filin.Abstractions` provides core interfaces, primitives, annotation attributes, and the incremental source generator for the **Filin Event Sourcing framework** with native support for **Dynamic Consistency Boundaries (DCB)**. These contracts are implemented by the `Filin` package and its providers.

The bundled source generator inspects attributes on events, commands, queries, projectors, chained projectors, and deciders and emits boilerplate such as `GetTags()`, `ToDcbEvent()`, `ProjectorId`, chained descriptor members and type-manifest registration. Types participating in generation must be declared `partial`.

## Key Features

* Defines `IMediator`, `ICommand<TState>`, `IQuery<TProjection>`, `IProjector<TState>`, `IChainedProjector<TState>`, `IDecider<TCommand, TState>`, `IEventStore`, `IProjectionStore`, and related primitives.
* Defines attributes `[EventType]`, `[EventTag]`, `[QueryEventTypes]`, `[QueryTagParameters]`, `[QueryTags]`, `[Projector]`, `[ChainedProjector]`, `[ChainStage]`, `[ChainStageTag]`, and `[Decider]`.
* Provides DCB primitives such as `DcbQuery`, `EventType`, `Tag`, `EventPosition`, `DcbEvent`, `ReadResult`, and `DecideResult`.
* Includes chained read contracts: `IEventStore.ReadWithCheckpointAsync(query, after, cancellationToken)` returns materialized events plus the global store `Checkpoint` from one consistent snapshot, and the generator emits chain descriptors, stage query builders, composite state projection dispatch and manifest registration for `[ChainedProjector]` types.
* Includes Roslyn analyzers for chained projector declarations and tag sources (`FILIN206`, `FILIN207`, `FILIN208`) and adapted projector/tag rules (`FILIN203`, `FILIN204`, `FILIN205`, `FILIN401`, `FILIN403`, `FILIN404`, `FILIN501`).
* Ships the source generator and code fixes as analyzers inside this package (they are not separate NuGet packages).

## How to Use

```csharp
using Filin;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("CourseCreated")]
        public sealed record CourseCreated([EventTag("course")] Guid CourseId, string Name);
    }
}

public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    string Name) : ICommand<CourseNameState>;
```

The generated `GetTags()` on `CreateCourse` produces the tag set from `[EventTag]`; `ToDcbEvent(command.GetTags())` turns an event into a `DcbEvent` carrying those tags.

For projectors, the generator emits both `ProjectorId` and `InMemoryOnly` static members. Use `[Projector("Orders", InMemoryOnly = true)]` to keep a projection only in memory and skip `IProjectionStore` loads and saves; the in-memory cache and event replay still work.

Chained reads compose independent stage projectors into a composite state. A `partial` descriptor implements `IChainedProjector<TState>` and declares stages and tag sources with attributes:

```csharp
[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
```

The generator emits `ChainStageCount`, `GetStageQuery(int stage, Tags commandTags, TState? state)`, `GetQuery`, `GetProjectionId`, stage-dispatched `Project` overloads and `InMemoryOnly => true` for chain descriptors. `[ChainedProjector]` exposes only `Name` and `Version`; chain state is never persisted. Use `[ChainStageTag(stage, "param")]` for command-sourced tags, `From` to remap a command tag, and `FromStage` + `FromState` for scalar or collection tags derived from an earlier stage state.

## Main Types

* `Filin.IMediator`
* `Filin.ICommand<TState>`
* `Filin.IQuery<TProjection>`
* `Filin.IProjector<TState>`
* `Filin.IChainedProjector<TState>`
* `Filin.IDecider<TCommand, TState>`
* `Filin.Storage.IEventStore` (including `ReadWithCheckpointAsync`)
* `Filin.Storage.IProjectionStore`
* `Filin.Storage.ReadResult`
* `Filin.EventTypeAttribute`, `Filin.EventTagAttribute`, `Filin.QueryEventTypesAttribute`, `Filin.QueryTagParametersAttribute`, `Filin.QueryTagsAttribute`, `Filin.ProjectorAttribute`, `Filin.ChainedProjectorAttribute`, `Filin.ChainStageAttribute`, `Filin.ChainStageTagAttribute`, `Filin.DeciderAttribute`
* `Filin.DcbQuery`, `Filin.EventType`, `Filin.Tag`, `Filin.EventPosition`

## Additional Documentation

* [Filin framework](https://github.com/ppetukhov/filin)
* [Getting Started](https://github.com/ppetukhov/filin/blob/main/docs/en/getting-started.md)
* [Architecture](https://github.com/ppetukhov/filin/blob/main/docs/en/architecture.md)
* [Chained Reads](https://github.com/ppetukhov/filin/blob/main/docs/en/chained-reads.md)
* [Analyzer Rules](https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md)
* [DCB Specification](https://dcb.events/specification/)

## Related Packages

| Package | Version | Description |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Mediator implementation and JSON storage serializer. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-based implementation of the Filin `IEventStore`. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-based implementation of the Filin `IProjectionStore`. |

## Feedback & Contributing

Filin.Abstractions is released as open source under the [MIT license](https://licenses.nuget.org/MIT). Bug reports and contributions are welcome at [the GitHub repository](https://github.com/ppetukhov/filin).
