# Benchmarks

[English](benchmarks.md) | [Русский](../ru/benchmarks.md)

The project `benchmarks/Filin.Benchmarks` contains reproducible benchmarks:

- **BenchmarkDotNet microbenchmark** (`CommandBenchmarks.ExecuteCommand`) measures the end-to-end latency of one `IMediator.ExecuteAsync` call that creates a new entity in PostgreSQL.
- **Load runner** (`--mode load`) measures the concurrent, non-conflicting command scenario that was previously described without methodology: `N` commands creating unique entity tags, executed with bounded concurrency, reporting wall-clock time, throughput, and latency percentiles.

## Environment

- .NET 10
- PostgreSQL from the repository Docker image (includes `pg_cron`)
- Database initialized by `postgres/init/*.sql` via the `db` service in `eng/docker/docker-compose.yml`

## Run locally

Start a dedicated database project so it does not touch your development data:

```bash
cp .env.example .env
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-benchmarks up -d --build db
```

Then run either mode from the repository root:

```bash
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --mode load --commands 5000 --concurrency 64 --warmup 100 --output benchmarks-result.json
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --filter '*CommandBenchmarks*'
```

The connection strings default to the Compose development users and can be overridden with `FILIN_EVENTSTORE_CONNECTION` and `FILIN_PROJECTIONSTORE_CONNECTION`. For clean measurements, remove the volume between runs (`docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-benchmarks down -v`).

## Run in GitHub Actions

Use the manual **Benchmarks** workflow (`workflow_dispatch`) in GitHub Actions. It starts a fresh PostgreSQL container, runs the load scenario, and uploads the resulting JSON and logs as workflow artifacts. The workflow does not modify the repository. Copy the numbers from the artifact into this page (and the Russian translation), together with the runner image, commit SHA, date, command count, and concurrency.

Trigger inputs:

- `commands` — number of commands (default `5000`)
- `concurrency` — number of concurrent workers (default `64`)
- `warmup` — number of warmup commands (default `100`)
- `run_benchmark_dotnet` — also run the BenchmarkDotNet microbenchmark

## Recorded results

### Run 50930338526 — 2026-12-21

- **Workflow run**: [Benchmarks #50930338526](https://github.com/ppetukhov/filin/actions/runs/50930338526)
- **Commit**: `fa66e42332aae488470f615bc29d78424dd57c9f`
- **Artifact**: `benchmark-results` (`load-result.json`, `environment.txt`, logs)
- **Runner**: GitHub Actions `ubuntu-latest` (`ubuntu26` image `20261214.36.1`), Ubuntu 26.04.1 LTS, Linux 7.0.0-1024-azure x86_64
- **CPU**: AMD EPYC 9V74 3.69 GHz, 4 logical / 2 physical cores
- **Runtime**: .NET SDK 10.0.405, .NET runtime 10.0.16
- **Database**: PostgreSQL 19.0 (Debian) in Docker 29.4.2, initialized from `postgres/init/*.sql`

Load scenario (`--commands 5000 --concurrency 64 --warmup 100`):

| Metric | Value |
| --- | --- |
| Failures | 0 |
| Total duration | 11.894 s |
| Throughput | 420.4 commands/s |
| Average latency | 151.157 ms |
| p50 latency | 151.66 ms |
| p95 latency | 189.01 ms |
| p99 latency | 200.276 ms |
| Max latency | 220.681 ms |

BenchmarkDotNet v0.15.8, `CommandBenchmarks.ExecuteCommand` (`DefaultJob`, N = 99, 1 outlier removed at 13.52 ms):

| Method | Mean | Error | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| ExecuteCommand | 8.558 ms | 0.5713 ms | 1.675 ms | 18.57 KB |

These numbers were produced on a GitHub-hosted runner and vary between runs; the commit SHA, parameters, and environment above are recorded for reproducibility. Re-run the manual **Benchmarks** workflow to add newer results rather than overwriting the history without a reference.
