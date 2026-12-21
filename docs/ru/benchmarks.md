# Бенчмарки

[English](../en/benchmarks.md) | [Русский](benchmarks.md)

Проект `benchmarks/Filin.Benchmarks` содержит воспроизводимые бенчмарки:

- **Микробенчмарк BenchmarkDotNet** (`CommandBenchmarks.ExecuteCommand`) измеряет сквозную задержку одного вызова `IMediator.ExecuteAsync`, создающего новую сущность в PostgreSQL.
- **Load runner** (`--mode load`) измеряет сценарий конкурентных непротиворечивых команд, который ранее упоминался без методики: `N` команд создают уникальные теги сущностей с ограниченной конкурентностью; выводятся общее время, пропускная способность и перцентили задержки.

## Окружение

- .NET 10
- PostgreSQL из Docker-образа репозитория (с `pg_cron`)
- База инициализируется скриптами `postgres/init/*.sql` через сервис `db` в `docker-compose.yml`

## Локальный запуск

Запустите отдельный Compose-проект, чтобы не затрагивать рабочие данные:

```bash
docker compose -p filin-benchmarks up -d --build db
```

Затем из корня репозитория запустите нужный режим:

```bash
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --mode load --commands 5000 --concurrency 64 --warmup 100 --output benchmarks-result.json
dotnet run --project benchmarks/Filin.Benchmarks -c Release -- --filter '*CommandBenchmarks*'
```

По умолчанию строки подключения используют dev-пользователей из Compose; их можно переопределить через `FILIN_EVENTSTORE_CONNECTION` и `FILIN_PROJECTIONSTORE_CONNECTION`. Для чистых замеров удалите volume между запусками (`docker compose -p filin-benchmarks down -v`).

## Запуск в GitHub Actions

Используйте ручной workflow **Benchmarks** (`workflow_dispatch`) в GitHub Actions. Он поднимает свежий контейнер PostgreSQL, запускает load-сценарий и загружает JSON и логи как артефакты workflow. Workflow не изменяет репозиторий. Перенесите цифры из артефакта на эту страницу (и в русский перевод) вместе с образом runner'а, commit SHA, датой, числом команд и конкурентностью.

Входные параметры запуска:

- `commands` — число команд (по умолчанию `5000`)
- `concurrency` — число параллельных worker'ов (по умолчанию `64`)
- `warmup` — число прогревочных команд (по умолчанию `100`)
- `run_benchmark_dotnet` — дополнительно запустить микробенчмарк BenchmarkDotNet

## Записанные результаты

Результаты пока не зафиксированы. Запустите ручной workflow **Benchmarks** и внесите окружение и метрики сюда; не публикуйте числа без commit SHA, описания оборудования/runner'а и параметров запуска.
