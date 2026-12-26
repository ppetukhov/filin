# Filin.ProjectionStore.AdoNet

[![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.ProjectionStore.AdoNet/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.ProjectionStore.AdoNet/src/README.ru.md)

## About

`Filin.ProjectionStore.AdoNet` provides an ADO.NET-based `IProjectionStore` implementation for the **Filin Event Sourcing framework**.

> **Note:** Currently this package supports **PostgreSQL** only (the `Npgsql` invariant). Support for additional ADO.NET providers is planned for future releases.

## How to Use

### 1. Configure PostgreSQL

Initialize the database schema by executing **`PostgreSQL-ProjectionStore.sql`** (included in this package under `/scripts/`, also available in the repository) against your database:

```bash
psql -d your_database -f PostgreSQL-ProjectionStore.sql
```

The script creates objects in the current `search_path` (typically `public`).

### 2. Configure Filin

Set up the connection string and service settings in `appsettings.json` (avoid committing real credentials):

```json
{
  "ConnectionStrings": {
    "QuickStart": "Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
  },
  "Filin": {
    "ProjectionStore": {
      "ConnectionName": "QuickStart",
      "Invariant": "Npgsql"
    }
  }
}
```

`Invariant` defaults to `Npgsql` and can be omitted.

Register the projection store in DI:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProjectionStoreAdoNet();
```

Instead of `ConnectionName`, `Filin:ProjectionStore:ConnectionString` can be set directly. `AddProjectionStoreAdoNet(configure)` also accepts `ProjectionStoreAdoNetOptions` in code.

Projection snapshots are saved in batches in the background (batch size 10 or a 5-second flush) and failures are logged; projection state is always rebuildable from the event log.

Projectors marked with `[Projector(..., InMemoryOnly = true)]` never read or write this store; their projections are rebuilt from events and cached in memory only. If every projector is in-memory, `AddProjectionStoreAdoNet()` and the database connection can be omitted.

## Main Types

* `Filin.Configuration.ProjectionStoreAdoNetOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.ProjectionStore.AdoNet.ProjectionStore`

## Additional Documentation

* [Filin framework](https://github.com/ppetukhov/filin)
* [Getting Started](https://github.com/ppetukhov/filin/blob/main/docs/en/getting-started.md)
* [Architecture](https://github.com/ppetukhov/filin/blob/main/docs/en/architecture.md)
* [DCB Specification](https://dcb.events/specification/)

## Related Packages

| Package | Version | Description |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Mediator implementation and JSON storage serializer. |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Core primitives, attributes, interfaces, and the source generator. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-based implementation of the Filin `IEventStore`. |

## Feedback & Contributing

Filin.ProjectionStore.AdoNet is released as open source under the [MIT license](https://licenses.nuget.org/MIT). Bug reports and contributions are welcome at [the GitHub repository](https://github.com/ppetukhov/filin).
