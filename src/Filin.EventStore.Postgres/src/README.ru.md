# Filin.EventStore.Postgres

[![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.EventStore.Postgres/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.EventStore.Postgres/src/README.ru.md)

## О пакете

`Filin.EventStore.Postgres` содержит PostgreSQL-реализацию `IEventStore` для **Filin Event Sourcing framework** с нативной поддержкой **Dynamic Consistency Boundaries (DCB)**. Пакет предоставляет строго упорядоченный append-only журнал событий с запросами по тегам и проверкой оптимистической блокировки.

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

## Основные типы

* `Filin.Configuration.EventStorePostgresBackoff`
* `Filin.Configuration.EventStorePostgresOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.EventStore.Postgres.EventStore`

## Дополнительная документация

* [Filin framework](https://github.com/ppetukhov/filin)
* [Начало работы](https://github.com/ppetukhov/filin/blob/main/docs/ru/getting-started.md)
* [Архитектура](https://github.com/ppetukhov/filin/blob/main/docs/ru/architecture.md)
* [DCB Specification](https://dcb.events/specification/)

## Связанные пакеты

| Пакет | Версия | Описание |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Реализация медиатора и JSON-сериализатор хранилища. |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Базовые примитивы, атрибуты, интерфейсы и source generator. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-реализация `IProjectionStore` для Filin. |

## Обратная связь и участие

Filin.EventStore.Postgres распространяется как open source по [лицензии MIT](https://licenses.nuget.org/MIT). Сообщения об ошибках и pull requests приветствуются в [GitHub-репозитории](https://github.com/ppetukhov/filin).
