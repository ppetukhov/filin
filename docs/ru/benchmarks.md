# Бенчмарки

[English](../en/benchmarks.md) | [Русский](benchmarks.md)

Проект `benchmarks/Filin.Benchmarks` содержит воспроизводимые бенчмарки:

- **Микробенчмарк BenchmarkDotNet** (`CommandBenchmarks.ExecuteCommand`) измеряет сквозную задержку одного вызова `IMediator.ExecuteAsync`, создающего новую сущность в PostgreSQL.
- **Load runner** (`--mode load`) измеряет сценарий конкурентных непротиворечивых команд, который ранее упоминался без методики: `N` команд создают уникальные теги сущностей с ограниченной конкурентностью; выводятся общее время, пропускная способность и перцентили задержки.

## Окружение

- .NET 10
- PostgreSQL из Docker-образа репозитория (с `pg_cron`)
- База инициализируется скриптами `postgres/init/*.sql` через сервис `db` в `eng/docker/docker-compose.yml`

## Локальный запуск

Запустите отдельный Compose-проект, чтобы не затрагивать рабочие данные:

```bash
cp .env.example .env
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-benchmarks up -d --build db
```

Затем из корня репозитория запустите нужный режим:

```bash
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --mode load --commands 5000 --concurrency 64 --warmup 100 --output benchmarks-result.json
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --filter '*CommandBenchmarks*'
```

По умолчанию строки подключения используют dev-пользователей из Compose; их можно переопределить через `FILIN_EVENTSTORE_CONNECTION` и `FILIN_PROJECTIONSTORE_CONNECTION`. Для чистых замеров удалите volume между запусками (`docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-benchmarks down -v`).

## Запуск в GitHub Actions

Используйте ручной workflow **Benchmarks** (`workflow_dispatch`) в GitHub Actions. Он поднимает свежий контейнер PostgreSQL, запускает load-сценарий и загружает JSON и логи как артефакты workflow. Workflow не изменяет репозиторий. Перенесите цифры из артефакта на эту страницу (и в русский перевод) вместе с образом runner'а, commit SHA, датой, числом команд и конкурентностью.

Входные параметры запуска:

- `commands` — число команд (по умолчанию `5000`)
- `concurrency` — число параллельных worker'ов (по умолчанию `64`)
- `warmup` — число прогревочных команд (по умолчанию `100`)
- `run_benchmark_dotnet` — дополнительно запустить микробенчмарк BenchmarkDotNet

## Записанные результаты

### Запуск 50930338526 — 2026-12-21

- **Workflow run**: [Benchmarks #50930338526](https://github.com/ppetukhov/filin/actions/runs/50930338526)
- **Коммит**: `fa66e42332aae488470f615bc29d78424dd57c9f`
- **Артефакт**: `benchmark-results` (`load-result.json`, `environment.txt`, логи)
- **Runner**: GitHub Actions `ubuntu-latest` (образ `ubuntu26` `20261214.36.1`), Ubuntu 26.04.1 LTS, Linux 7.0.0-1024-azure x86_64
- **CPU**: AMD EPYC 9V74 3.69 GHz, 4 логических / 2 физических ядра
- **Среда выполнения**: .NET SDK 10.0.405, .NET runtime 10.0.16
- **База данных**: PostgreSQL 19.0 (Debian) в Docker 29.4.2, инициализирована скриптами `postgres/init/*.sql`

Load-сценарий (`--commands 5000 --concurrency 64 --warmup 100`):

| Метрика | Значение |
| --- | --- |
| Ошибки | 0 |
| Общая длительность | 11.894 s |
| Пропускная способность | 420.4 команд/с |
| Средняя задержка | 151.157 ms |
| p50 задержка | 151.66 ms |
| p95 задержка | 189.01 ms |
| p99 задержка | 200.276 ms |
| Максимальная задержка | 220.681 ms |

BenchmarkDotNet v0.15.8, `CommandBenchmarks.ExecuteCommand` (`DefaultJob`, N = 99, 1 выброс удалён на 13.52 ms):

| Метод | Mean | Error | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| ExecuteCommand | 8.558 ms | 0.5713 ms | 1.675 ms | 18.57 KB |

Эти цифры получены на GitHub-hosted runner и колеблются между запусками; commit SHA, параметры и окружение выше зафиксированы для воспроизводимости. При повторном запуске ручного workflow **Benchmarks** добавляйте новые результаты, а не перезаписывайте историю без указания контекста.
