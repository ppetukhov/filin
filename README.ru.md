# <img src="assets/icon.png" alt="Логотип Filin" height="45" align="top"> Filin

[English](README.md) | [Русский](README.ru.md)

[![CI](https://github.com/ppetukhov/filin/actions/workflows/ci.yml/badge.svg)](https://github.com/ppetukhov/filin/actions/workflows/ci.yml)
[![codecov](https://codecov.io/gh/ppetukhov/filin/branch/main/graph/badge.svg)](https://codecov.io/gh/ppetukhov/filin)

**Filin** — framework для Event Sourcing с поддержкой **Dynamic Consistency Boundaries (DCB)**. Он включает PostgreSQL append-only event store со строгим глобальным порядком и PostgreSQL projection store.

## Основные компоненты

- **Mediator**: координирует выполнение команд и read-only запросов через `IMediator`.
- **Event Store**: `Filin.EventStore.Postgres` предоставляет append-only журнал событий PostgreSQL с глобальным порядком, запросами по тегам, оптимистической проверкой конфликтов и потоковой подпиской.
- **Projection Store**: `Filin.ProjectionStore.AdoNet` (сейчас только PostgreSQL) сохраняет снимки проекций, чтобы не переигрывать журнал с нуля.

## Пакеты

| Пакет | Версия | Описание |
| ------- | ---------- | ---------- |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Базовые примитивы, атрибуты, интерфейсы и встроенный source generator. |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Реализация `IMediator` и JSON-сериализатор хранилища. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-реализация `IEventStore`. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-реализация `IProjectionStore` (PostgreSQL). |

## Требования

- .NET 11 SDK для сборки из исходников (пакеты нацелены на `net10.0` и `net11.0`; приложения в этом репозитории нацелены на `net11.0`).
- PostgreSQL с предварительно загруженным расширением `pg_cron` (`shared_preload_libraries = 'pg_cron'`). Скрипт event store также планирует обслуживание партиций через `pg_cron`.

## Быстрый старт

Установите пакеты:

```bash
dotnet add package Filin
dotnet add package Filin.EventStore.Postgres
dotnet add package Filin.ProjectionStore.AdoNet
```

Примените SQL-скрипты из пакетов (также доступны в `src/*/src/Scripts/`):

```bash
psql -d filin -f src/Filin.EventStore.Postgres/src/Scripts/PostgreSQL-EventStore.sql
psql -d filin -f src/Filin.ProjectionStore.AdoNet/src/Scripts/PostgreSQL-ProjectionStore.sql
```

Зарегистрируйте Filin в `Program.cs`:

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

Настройте строку подключения и имена подключений в `appsettings.json` (не коммитьте реальные пароли; используйте user secrets или переменные окружения):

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

`Invariant` по умолчанию равен `Npgsql`, его можно не указывать. События, команды, проекторы и deciders используют атрибуты и `partial`-типы; source generator из `Filin.Abstractions` генерирует `GetTags()` и `ToDcbEvent()`.

## Документация

- [Начало работы](docs/ru/getting-started.md) — полная настройка и пошаговый разбор компилируемого sample ([English](docs/en/getting-started.md)).
- [Архитектура](docs/ru/architecture.md) — концепции DCB, жизненные циклы команд и запросов, повторы и сохранение проекций ([English](docs/en/architecture.md)).
- [Примеры](docs/ru/examples/README.md) — девять доменных примеров DCB на Filin ([English](docs/en/examples/README.md)).
- [Playground](playground/Playground.Web/README.md) — запуск полного примера локально.
- [Бенчмарки](docs/ru/benchmarks.md) — методика воспроизводимых замеров и GitHub Actions workflow ([English](docs/en/benchmarks.md)).
- [DCB Specification](https://dcb.events/specification/) и [Related topics](https://dcb.events/topics/).

Компилируемый sample Quick Start находится в [`samples/QuickStart`](samples/QuickStart), бенчмарки — в [`benchmarks/Filin.Benchmarks`](benchmarks/Filin.Benchmarks).

## Статус проекта

Проект находится в pre-1.0 (`0.x`) разработке и может вводить breaking changes между минорными версиями. История релизов — в [CHANGELOG.md](CHANGELOG.md).

## Архитектурные компромиссы

- **Единый логический писатель**: рассчитано на одного логического писателя на bounded context (один узел или active-passive). PostgreSQL сериализует добавления и проверку оптимистической блокировки по глобальному журналу.
- **Без горизонтального шардирования записи**: если запись нужно шардировать на несколько кластеров, Filin не подходит; DCB опирается на единый монотонный глобальный порядок событий.

## Участие и поддержка

- [Руководство по участию](CONTRIBUTING.md)
- [Кодекс поведения](CODE_OF_CONDUCT.md)
- [Политика безопасности](SECURITY.md)
- [История изменений](CHANGELOG.md)

## Лицензия

Проект распространяется по лицензии MIT — подробности в файле [LICENSE](LICENSE).
