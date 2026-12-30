# <img src="assets/icon.png" alt="Filin logo" height="45" align="top"> Filin

[English](README.md) | [Русский](README.ru.md)

[![CI](https://github.com/ppetukhov/filin/actions/workflows/ci.yml/badge.svg)](https://github.com/ppetukhov/filin/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/ppetukhov/filin/branch/main/graph/badge.svg)](https://codecov.io/gh/ppetukhov/filin)

**Filin** is an Event Sourcing framework with **Dynamic Consistency Boundaries (DCB)** support. It includes a PostgreSQL-backed append-only event store with strict global ordering and a PostgreSQL projection store.

## Design-time safety

Filin's source generators and Roslyn analyzers encode domain contracts in the build: a missing discovery attribute, an undeclared event version, or a tag no projector consumes becomes a warning with a quick fix in your IDE instead of a silent gap at runtime. Every diagnostic has a stable `FILIN` ID and a Roslyn category, and descriptions are localized for English and Russian IDE locales.

![Illustrative animation: FILIN203 adds the Projector attribute and FILIN404 adds QueryEventTypes to CreateCourseProjector](assets/design-time-safety.gif)

Illustrative animation of Filin's real analyzer diagnostics and quick fixes: `FILIN203` adds `[Projector("CreateCourse")]`, then `FILIN404` adds `[QueryEventTypes]`.

![Illustrative animation: FILIN301 replaces a CourseRenamed reference with CourseRenamed@1 and FILIN501 replaces the unused member EventTag with course](assets/analyzer-quickfix.gif)

Illustrative animation of Filin's real analyzer diagnostics and quick fixes: `FILIN301` updates the versioned event reference to `CourseRenamed@1`, then `FILIN501` aligns an unused command tag with its projector's `course` tag.

Rule groups ([Analyzer Rules](docs/en/analyzer-rules.md)):

- `FILIN101` — source-generated members require `partial` types.
- `FILIN201`–`FILIN205` — decider and projector type contracts: discovery attributes, matching interfaces, and projector names; `FILIN206`–`FILIN208` cover chained projector declarations.
- `FILIN301`–`FILIN304` — event types: unknown query references, invalid names, duplicates, and declarations no query selects.
- `FILIN401`–`FILIN404` — query selection and query tags: tag parameters, tag literals, query identifiers, and missing `[QueryEventTypes]`.
- `FILIN501`–`FILIN502` — event tags: tags no projector consumes and invalid tag names.

**New to Filin?** Follow the [Getting Started](docs/en/getting-started.md) guide, then read [Analyzer Rules](docs/en/analyzer-rules.md), and explore the [Examples](docs/en/examples/README.md).

## Key components

- **Mediator**: coordinates command execution and read-only queries through `IMediator`.
- **Event Store**: `Filin.EventStore.Postgres` provides an append-only PostgreSQL event log with global ordering, tag-based queries, optimistic concurrency checks, and streaming.
- **Projection Store**: `Filin.ProjectionStore.AdoNet` (currently PostgreSQL only) persists projection snapshots to avoid replaying the log from scratch.

## Packages

| Package | Version | Description |
| --------- | ------------- | ------------- |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Core primitives, attributes, interfaces, and the bundled source generator. |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | `IMediator` implementation and JSON storage serializer. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL `IEventStore` implementation. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET `IProjectionStore` implementation (PostgreSQL). |

## Requirements

- .NET 11 SDK for building from source (packages target `net10.0` and `net11.0`; applications in this repository target `net11.0`).
- PostgreSQL with the `pg_cron` extension preloaded (`shared_preload_libraries = 'pg_cron'`). The event store script also schedules partition maintenance through `pg_cron`.

## Quick Start

Install the packages:

```bash
dotnet add package Filin
dotnet add package Filin.EventStore.Postgres
dotnet add package Filin.ProjectionStore.AdoNet
```

Apply the schema scripts from the packages (also available in `src/*/src/Scripts/`):

```bash
psql -d filin -f src/Filin.EventStore.Postgres/src/Scripts/PostgreSQL-EventStore.sql
psql -d filin -f src/Filin.ProjectionStore.AdoNet/src/Scripts/PostgreSQL-ProjectionStore.sql
```

Register Filin in `Program.cs`:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddFilin()
    .AddEventStorePostgres()
    .AddProjectionStoreAdoNet()
    .AddTypeManifestAssembly(typeof(DomainEvents.V1.CourseCreated).Assembly);

var app = builder.Build();
app.Run();
```

Configure a connection string and connection names in `appsettings.json` (do not commit real credentials; use user secrets or environment variables):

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

`Invariant` defaults to `Npgsql` and can be omitted. Events, commands, projectors, and deciders use attributes and `partial` types; the source generator bundled with `Filin.Abstractions` emits `GetTags()` and `ToDcbEvent()`.

## Documentation

- [Getting Started](docs/en/getting-started.md) — complete setup and a compilable sample walkthrough ([Русский](docs/ru/getting-started.md)).
- [Architecture](docs/en/architecture.md) — DCB concepts, command/query lifecycles, retry and persistence behavior ([Русский](docs/ru/architecture.md)).
- [Examples](docs/en/examples/README.md) — nine DCB domains implemented with Filin ([Русский](docs/ru/examples/README.md)).
- [Samples](samples/README.md) — run the QuickStart host and explore the standalone DCB examples.
- [Benchmarks](docs/en/benchmarks.md) — reproducible benchmark methodology and GitHub Actions workflow ([Русский](docs/ru/benchmarks.md)).
- [DCB Specification](https://dcb.events/specification/) and [Related topics](https://dcb.events/topics/).

The compilable Quick Start sample lives in [`samples/QuickStart`](samples/QuickStart), and benchmarks live in [`benchmarks/Filin.Benchmarks`](benchmarks/Filin.Benchmarks).

## Project status

The project is in pre-1.0 (`0.x`) development and may introduce breaking changes between minor versions. See [CHANGELOG.md](CHANGELOG.md) for release history.

## Architectural trade-offs

- **Single logical writer**: designed for one logical writer per bounded context (single node or active-passive). PostgreSQL serializes appends and optimistic-concurrency validation against the global log.
- **No horizontal write sharding**: if writes must be sharded across multiple clusters, Filin is not the right tool; DCB relies on a single monotonic global event order.

## Contributing and support

- [Contributing guide](CONTRIBUTING.md)
- [Code of Conduct](CODE_OF_CONDUCT.md)
- [Security policy](SECURITY.md)
- [Changelog](CHANGELOG.md)

## License

This project is licensed under the MIT License — see the [LICENSE](LICENSE) file for details.
