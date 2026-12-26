# QuickStart sample

Compilable implementation of the walkthrough in [Getting Started](../../docs/en/getting-started.md) ([Русский](../../docs/ru/getting-started.md)).

Projects:

- `QuickStart.Domain` — events, commands, read models, projectors, deciders, domain errors, and the custom `UnexpectedEventTypeException`.
- `QuickStart.Web` — minimal API host with endpoints for creating courses and students, subscribing a student, and querying active courses.
- `tests/QuickStart.Tests` — unit tests for deciders/projectors, documentation snippet synchronization, and EN/RU docs parity.

Run locally from the repository root:

```bash
cp .env.example .env
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-quickstart up -d --build db
dotnet run --project samples/QuickStart/QuickStart.Web
```

The default `appsettings.json` connects to the Compose database roles. For a standalone PostgreSQL instance initialized with the packaged scripts, override both connection strings:

```bash
export ConnectionStrings__EventStore="Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
export ConnectionStrings__ProjectionStore="$ConnectionStrings__EventStore"
dotnet run --project samples/QuickStart/QuickStart.Web
```

Run tests:

```bash
dotnet test --project samples/QuickStart/tests/QuickStart.Tests/QuickStart.Tests.csproj -c Release
```
