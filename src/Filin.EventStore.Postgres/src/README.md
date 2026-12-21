# Filin.EventStore.Postgres

[![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.EventStore.Postgres/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.EventStore.Postgres/src/README.ru.md)

## About

`Filin.EventStore.Postgres` provides a PostgreSQL-based `IEventStore` implementation for the **Filin Event Sourcing framework** with native support for **Dynamic Consistency Boundaries (DCB)**. It provides a strictly ordered append-only event log with tag-based queries and optimistic concurrency checks.

## How to Use

### 1. Configure PostgreSQL

Install and enable the **`pg_cron`** extension before applying the schema. It is used to schedule automated creation of new table partitions.

> **Note:** `pg_cron` requires `shared_preload_libraries = 'pg_cron'` in `postgresql.conf` and a PostgreSQL restart. The schema script must be run with permission to create extensions and cron jobs (for example, as the database owner).

Initialize the schema by executing **`PostgreSQL-EventStore.sql`** (included in this package under `/scripts/`, also available in the repository) against your database:

```bash
psql -d your_database -f PostgreSQL-EventStore.sql
```

The script creates objects in the current `search_path` (typically `public`) and schedules the `dcb-auto-partition-job` cron job. If you use a dedicated schema and role, configure the role's `search_path` accordingly.

Ordered script execution matters: apply `PostgreSQL-EventStore.sql` before the application starts. The script is idempotent for existing objects, but review any custom database settings before re-running it.

### 2. Configure Filin

Set up the connection string and service settings in `appsettings.json` (avoid committing real credentials):

```json
{
  "ConnectionStrings": {
    "QuickStart": "Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
  },
  "Filin": {
    "EventStore": {
      "ConnectionName": "QuickStart"
    }
  }
}
```

Register the PostgreSQL event store in DI:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEventStorePostgres();
```

Instead of `ConnectionName`, `Filin:EventStore:ConnectionString` can be set directly. `AddEventStorePostgres(configure)` also accepts `EventStorePostgresOptions` in code.

## Main Types

* `Filin.Configuration.EventStorePostgresBackoff`
* `Filin.Configuration.EventStorePostgresOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.EventStore.Postgres.EventStore`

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
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-based implementation of the Filin `IProjectionStore`. |

## Feedback & Contributing

Filin.EventStore.Postgres is released as open source under the [MIT license](https://licenses.nuget.org/MIT). Bug reports and contributions are welcome at [the GitHub repository](https://github.com/ppetukhov/filin).
