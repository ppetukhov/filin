# Filin.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.ru.md)

## About

`Filin.Abstractions` provides core interfaces, primitives, annotation attributes, and the incremental source generator for the **Filin Event Sourcing framework** with native support for **Dynamic Consistency Boundaries (DCB)**. These contracts are implemented by the `Filin` package and its providers.

The bundled source generator inspects attributes on events, commands, queries, projectors, and deciders and emits boilerplate such as `GetTags()` and `ToDcbEvent()`. Types participating in generation must be declared `partial`.

## Key Features

* Defines `IMediator`, `ICommand<TState>`, `IQuery<TProjection>`, `IProjector<TState>`, `IDecider<TCommand, TState>`, `IEventStore`, `IProjectionStore`, and related primitives.
* Defines attributes `[EventType]`, `[EventTag]`, `[QueryEventTypes]`, `[QueryTagParameters]`, `[QueryTags]`, `[Projector]`, and `[Decider]`.
* Provides DCB primitives such as `DcbQuery`, `EventType`, `Tag`, `EventPosition`, `DcbEvent`, and `DecideResult`.
* Ships the source generator as an analyzer inside this package (it is not a separate NuGet package).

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

## Main Types

* `Filin.IMediator`
* `Filin.ICommand<TState>`
* `Filin.IQuery<TProjection>`
* `Filin.IProjector<TState>`
* `Filin.IDecider<TCommand, TState>`
* `Filin.Storage.IEventStore`
* `Filin.Storage.IProjectionStore`
* `Filin.EventTypeAttribute`, `Filin.EventTagAttribute`, `Filin.QueryEventTypesAttribute`, `Filin.QueryTagParametersAttribute`, `Filin.QueryTagsAttribute`, `Filin.ProjectorAttribute`, `Filin.DeciderAttribute`
* `Filin.DcbQuery`, `Filin.EventType`, `Filin.Tag`, `Filin.EventPosition`

## Additional Documentation

* [Filin framework](https://github.com/ppetukhov/filin)
* [Getting Started](https://github.com/ppetukhov/filin/blob/main/docs/en/getting-started.md)
* [Architecture](https://github.com/ppetukhov/filin/blob/main/docs/en/architecture.md)
* [DCB Specification](https://dcb.events/specification/)

## Related Packages

| Package | Version | Description |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Mediator implementation and JSON storage serializer. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-based implementation of the Filin `IEventStore`. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-based implementation of the Filin `IProjectionStore`. |

## Feedback & Contributing

Filin.Abstractions is released as open source under the [MIT license](https://licenses.nuget.org/MIT). Bug reports and contributions are welcome at [the GitHub repository](https://github.com/ppetukhov/filin).
