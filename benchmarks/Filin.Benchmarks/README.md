# Filin.Benchmarks

Reproducible benchmarks for Filin. Methodology and recorded results are documented in [Benchmarks](../../docs/en/benchmarks.md) ([Русский](../../docs/ru/benchmarks.md)).

## Modes

Run the concurrent non-conflicting command load scenario with:

```bash
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --mode load --commands 5000 --concurrency 64 --warmup 100 --output benchmarks-result.json
```

Run the BenchmarkDotNet command microbenchmark with:

```bash
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --filter '*CommandBenchmarks*'
```

## Database

Start a dedicated PostgreSQL instance from the repository Compose file:

```bash
cp .env.example .env
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-benchmarks up -d --build db
```

Connection strings default to the Compose development users and can be overridden with `FILIN_EVENTSTORE_CONNECTION` and `FILIN_PROJECTIONSTORE_CONNECTION`. Use a fresh volume for clean measurements:

```bash
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-benchmarks down -v
```

You can also trigger the manual **Benchmarks** GitHub Actions workflow (`workflow_dispatch`), which runs the same scenario in CI and uploads JSON and logs as artifacts.
