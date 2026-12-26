# Filin.ProjectionStore.AdoNet

[![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.ProjectionStore.AdoNet/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.ProjectionStore.AdoNet/src/README.ru.md)

## О пакете

`Filin.ProjectionStore.AdoNet` содержит ADO.NET-реализацию `IProjectionStore` для **Filin Event Sourcing framework**.

> **Примечание:** сейчас пакет поддерживает только **PostgreSQL** (инвариант `Npgsql`). Поддержка других ADO.NET-провайдеров запланирована в будущих версиях.

## Использование

### 1. Настройка PostgreSQL

Инициализируйте схему базы, выполнив **`PostgreSQL-ProjectionStore.sql`** (входит в пакет в каталоге `/scripts/`, также доступен в репозитории) для вашей базы:

```bash
psql -d your_database -f PostgreSQL-ProjectionStore.sql
```

Скрипт создаёт объекты в текущем `search_path` (обычно `public`).

### 2. Настройка Filin

Укажите строку подключения и настройки сервиса в `appsettings.json` (не коммитьте реальные учётные данные):

```json
{
  "ConnectionStrings": {
    "QuickStart": "Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
  },
  "Filin": {
    "ProjectionStore": {
      "ConnectionName": "QuickStart",
      "Invariant": "Npgsql"
    }
  }
}
```

`Invariant` по умолчанию равен `Npgsql`, его можно не указывать.

Зарегистрируйте projection store в DI:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProjectionStoreAdoNet();
```

Вместо `ConnectionName` можно напрямую задать `Filin:ProjectionStore:ConnectionString`. Метод `AddProjectionStoreAdoNet(configure)` также принимает `ProjectionStoreAdoNetOptions` в коде.

Снимки проекций сохраняются пакетами в фоне (размер батча 10 или сброс каждые 5 секунд), ошибки логируются; состояние проекции всегда можно пересобрать из журнала событий.

Проекторы с `[Projector(..., InMemoryOnly = true)]` не читают и не пишут в этот store: их проекции пересобираются из событий и кэшируются только в памяти. Если все проекторы in-memory, `AddProjectionStoreAdoNet()` и подключение к базе можно не настраивать.

## Основные типы

* `Filin.Configuration.ProjectionStoreAdoNetOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.ProjectionStore.AdoNet.ProjectionStore`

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
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-реализация `IEventStore` для Filin. |

## Обратная связь и участие

Filin.ProjectionStore.AdoNet распространяется как open source по [лицензии MIT](https://licenses.nuget.org/MIT). Сообщения об ошибках и pull requests приветствуются в [GitHub-репозитории](https://github.com/ppetukhov/filin).
