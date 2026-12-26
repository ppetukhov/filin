# Filin

[![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin/src/README.ru.md)

## About

`Filin` provides the `IMediator` implementation for the **Filin Event Sourcing framework** with native support for **Dynamic Consistency Boundaries (DCB)**. It coordinates command execution and read-only queries and includes the default JSON storage serializer.

## Key Features

* **Unified Execution**: processes write **Commands** (deciders, invariant checks, guarded event appends) and read-optimized **Queries** (projection catch-up) through `Filin.IMediator`.
* **JSON Serialization**: provides the default `Filin.Storage.IStorageSerializer` implementation.

## How to Use

Register Filin and the storage providers in `Program.cs`:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddFilin()
    .AddEventStorePostgres()
    .AddProjectionStoreAdoNet()
    // Registers generated type manifests from all supplied assemblies.
    .AddTypeManifestAssembly(typeof(DomainEvents.V1.CourseCreated).Assembly);

var app = builder.Build();
```

Configure connection names in `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "QuickStart": "Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
  },
  "Filin": {
    "EventStore": {
      "ConnectionName": "QuickStart"
    },
    "ProjectionStore": {
      "ConnectionName": "QuickStart",
      "Invariant": "Npgsql"
    }
  }
}
```

Events, commands, projectors, and deciders use attributes and `partial` types; the source generator bundled with `Filin.Abstractions` emits `GetTags()` and `ToDcbEvent()`. Domain invariant violations are returned as `ExecuteResult.IsSuccess == false`, not as exceptions.

Note: implementations of `Filin.Storage.IEventStore` and `Filin.Storage.DataFlow.IAppendEventsBlock` must be registered in DI; `Filin.Storage.IProjectionStore` is required unless every projector uses `[Projector(..., InMemoryOnly = true)]`. Use [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) and [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) (or your own implementations).

## Main Types

* `Filin.Configuration.JsonStorageSerializerOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.IMediator`

## Additional Documentation

* [Filin framework](https://github.com/ppetukhov/filin)
* [Getting Started](https://github.com/ppetukhov/filin/blob/main/docs/en/getting-started.md)
* [Architecture](https://github.com/ppetukhov/filin/blob/main/docs/en/architecture.md)
* [DCB Specification](https://dcb.events/specification/)

## Related Packages

| Package | Version | Description |
| --------- | ------------- | ------------- |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Core primitives, attributes, interfaces, and the source generator. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-based implementation of the Filin `IEventStore`. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-based implementation of the Filin `IProjectionStore`. |

## Feedback & Contributing

Filin is released as open source under the [MIT license](https://licenses.nuget.org/MIT). Bug reports and contributions are welcome at [the GitHub repository](https://github.com/ppetukhov/filin).
