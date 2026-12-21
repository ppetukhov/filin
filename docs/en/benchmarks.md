# Benchmarks

[English](benchmarks.md) | [Русский](../ru/benchmarks.md)

The project `benchmarks/Filin.Benchmarks` contains reproducible benchmarks:

- **BenchmarkDotNet microbenchmark** (`CommandBenchmarks.ExecuteCommand`) measures the end-to-end latency of one `IMediator.ExecuteAsync` call that creates a new entity in PostgreSQL.
- **Load runner** (`--mode load`) measures the concurrent, non-conflicting command scenario that was previously described without methodology: `N` commands creating unique entity tags, executed with bounded concurrency, reporting wall-clock time, throughput, and latency percentiles.

## Environment

- .NET 10
- PostgreSQL from the repository Docker image (includes `pg_cron`)
- Database initialized by `postgres/init/*.sql` via the `db` service in `docker-compose.yml`

## Run locally

Start a dedicated database project so it does not touch your development data:

```bash
docker compose -p filin-benchmarks up -d --build db
```

Then run either mode from the repository root:

```bash
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --mode load --commands 5000 --concurrency 64 --warmup 100 --output benchmarks-result.json
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --filter '*CommandBenchmarks*'
```

The connection strings default to the Compose development users and can be overridden with `FILIN_EVENTSTORE_CONNECTION` and `FILIN_PROJECTIONSTORE_CONNECTION`. For clean measurements, remove the volume between runs (`docker compose -p filin-benchmarks down -v`).

## Run in GitHub Actions

Use the manual **Benchmarks** workflow (`workflow_dispatch`) in GitHub Actions. It starts a fresh PostgreSQL container, runs the load scenario, and uploads the resulting JSON and logs as workflow artifacts. The workflow does not modify the repository. Copy the numbers from the artifact into this page (and the Russian translation), together with the runner image, commit SHA, date, command count, and concurrency.

Trigger inputs:

- `commands` — number of commands (default `5000`)
- `concurrency` — number of concurrent workers (default `64`)
- `warmup` — number of warmup commands (default `100`)
- `run_benchmark_dotnet` — also run the BenchmarkDotNet microbenchmark

## Recorded results

No results have been recorded yet. Run the manual **Benchmarks** workflow and record the environment and metrics here; avoid publishing numbers without the commit SHA, hardware/runner description, and command parameters.
