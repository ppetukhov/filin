# Filin.EventStore.Postgres

[![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.EventStore.Postgres/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.EventStore.Postgres/src/README.ru.md)

## О пакете

`Filin.EventStore.Postgres` содержит PostgreSQL-реализацию `IEventStore` для **Filin Event Sourcing framework** с нативной поддержкой **Dynamic Consistency Boundaries (DCB)**. Пакет предоставляет строго упорядоченный append-only журнал событий с запросами по тегам, проверкой оптимистической блокировки и чтением с checkpoint из согласованного снимка для цепочек чтений.

## Использование

### 1. Настройка PostgreSQL

Установите и включите расширение **`pg_cron`** перед применением схемы. Оно используется для автоматического создания новых партиций таблиц.

> **Примечание:** для `pg_cron` требуется `shared_preload_libraries = 'pg_cron'` в `postgresql.conf` и перезапуск PostgreSQL. Скрипт схемы нужно запускать с правами на создание расширений и cron-задач (например, от имени владельца базы).

Инициализируйте схему, выполнив **`PostgreSQL-EventStore.sql`** (входит в пакет в каталоге `/scripts/`, также доступен в репозитории) для вашей базы:

```bash
psql -d your_database -f PostgreSQL-EventStore.sql
```

Скрипт создаёт объекты в текущем `search_path` (обычно `public`) и планирует cron-задачу `dcb-auto-partition-job`. Если вы используете отдельные схему и роль, настройте `search_path` для роли соответствующим образом.

Порядок выполнения важен: примените `PostgreSQL-EventStore.sql` до запуска приложения. Скрипт идемпотентен для существующих объектов, но перед повторным запуском проверьте пользовательские настройки базы.

### 2. Настройка Filin

Укажите строку подключения и настройки сервиса в `appsettings.json` (не коммитьте реальные учётные данные):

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

Зарегистрируйте PostgreSQL event store в DI:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEventStorePostgres();
```

Вместо `ConnectionName` можно напрямую задать `Filin:EventStore:ConnectionString`. Метод `AddEventStorePostgres(configure)` также принимает `EventStorePostgresOptions` в коде.

### 3. Чтение с checkpoint

`EventStore.ReadWithCheckpointAsync(DcbQuery query, EventPosition after, CancellationToken cancellationToken)` материализует подходящие события и возвращает `ReadResult(Events, Checkpoint)`, где `Checkpoint` — глобальная голова журнала из того же согласованного снимка оператора, что и события. Метод использует SQL-функции `dcb_read_events_with_checkpoint`, создаваемые `PostgreSQL-EventStore.sql`:

* фильтрующая перегрузка принимает `p_after_position` и необязательные элементы запроса;
* «слепая» перегрузка принимает только `p_after_position` для чтения без фильтра;
* запрос без совпадений возвращает пустой список событий и текущую глобальную голову журнала в checkpoint;
* пустой журнал возвращает checkpoint по умолчанию (`0`);
* события и checkpoint читаются из снимка одного оператора, поэтому цепочка чтений может сравнивать последующие чтения с checkpoint первого чтения.

`ReadAsync`, `Subscribe` и поведение записи не меняются.

## Основные типы

* `Filin.Configuration.EventStorePostgresBackoff`
* `Filin.Configuration.EventStorePostgresOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.EventStore.Postgres.EventStore`

## Дополнительная документация

* [Filin framework](https://github.com/ppetukhov/filin)
* [Начало работы](https://github.com/ppetukhov/filin/blob/main/docs/ru/getting-started.md)
* [Архитектура](https://github.com/ppetukhov/filin/blob/main/docs/ru/architecture.md)
* [Цепочки чтений](https://github.com/ppetukhov/filin/blob/main/docs/ru/chained-reads.md)
* [DCB Specification](https://dcb.events/specification/)

## Связанные пакеты

| Пакет | Версия | Описание |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Реализация медиатора и JSON-сериализатор хранилища. |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Базовые примитивы, атрибуты, интерфейсы и source generator. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-реализация `IProjectionStore` для Filin. |

## Обратная связь и участие

Filin.EventStore.Postgres распространяется как open source по [лицензии MIT](https://licenses.nuget.org/MIT). Сообщения об ошибках и pull requests приветствуются в [GitHub-репозитории](https://github.com/ppetukhov/filin).
