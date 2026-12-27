# Filin

[![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin/src/README.ru.md)

## О пакете

`Filin` содержит реализацию `IMediator` для **Filin Event Sourcing framework** с нативной поддержкой **Dynamic Consistency Boundaries (DCB)**. Пакет координирует выполнение команд и read-only запросов и включает JSON-сериализатор хранилища по умолчанию.

## Ключевые возможности

* **Единое выполнение**: обрабатывает write-**команды** (deciders, проверка инвариантов, защищённая запись событий) и read-**запросы** (догоняющая проекция) через `Filin.IMediator`.
* **Цепочки чтений**: `StateManager` загружает составные проекторы по стадиям до неподвижной точки через `IEventStore.ReadWithCheckpointAsync`, выводит теги из состояния более ранних стадий, перепроецирует буферы стадий в порядке `EventPosition`, собирает nullable-состояния стадий, обнаруживает ранние конфликты относительно checkpoint первого чтения и выбрасывает `MediatorException` после 32 итераций расширения. `CommandHandler` записывает команды с цепочкой чтений с `FailIfEventsMatch` равным объединению накопленных запросов и `After` равным high watermark, повторяя ранние конфликты и конфликты записи через существующий ограниченный цикл (максимум 10 конфликтов). Цепочные вызовы `IQuery<T>` загружают составное состояние без записи и проверки конфликтов по checkpoint. Состояние цепочки никогда не сохраняется и не кэшируется (сгенерированные дескрипторы имеют `InMemoryOnly = true`).
* **JSON-сериализация**: предоставляет реализацию `Filin.Storage.IStorageSerializer` по умолчанию.

## Использование

Зарегистрируйте Filin и провайдеры хранилищ в `Program.cs`:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddFilin()
    .AddEventStorePostgres()
    .AddProjectionStoreAdoNet()
    // Регистрирует сгенерированные манифесты типов из переданных сборок.
    .AddTypeManifestAssembly(typeof(DomainEvents.V1.CourseCreated).Assembly);

var app = builder.Build();
```

Настройте имена подключений в `appsettings.json`:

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

События, команды, проекторы и deciders используют атрибуты и `partial`-типы; source generator из `Filin.Abstractions` генерирует `GetTags()` и `ToDcbEvent()`. Нарушения доменных инвариантов возвращаются как `ExecuteResult.IsSuccess == false`, а не как исключения.

Примечание: реализации `Filin.Storage.IEventStore` и `Filin.Storage.DataFlow.IAppendEventsBlock` должны быть зарегистрированы в DI; `Filin.Storage.IProjectionStore` нужен, если хотя бы один проектор не использует `[Projector(..., InMemoryOnly = true)]` и не является дескриптором цепочки (состояние цепочки никогда не сохраняется). Пользовательские реализации `IEventStore` должны также реализовать `ReadWithCheckpointAsync`. Используйте [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) и [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) (или собственные реализации).

## Основные типы

* `Filin.Configuration.JsonStorageSerializerOptions`
* `Filin.DependencyInjection.FilinServiceCollectionExtensions`
* `Filin.IMediator`

## Дополнительная документация

* [Filin framework](https://github.com/ppetukhov/filin)
* [Начало работы](https://github.com/ppetukhov/filin/blob/main/docs/ru/getting-started.md)
* [Архитектура](https://github.com/ppetukhov/filin/blob/main/docs/ru/architecture.md)
* [Цепочки чтений](https://github.com/ppetukhov/filin/blob/main/docs/ru/chained-reads.md)
* [DCB Specification](https://dcb.events/specification/)

## Связанные пакеты

| Пакет | Версия | Описание |
| --------- | ------------- | ------------- |
| [Filin.Abstractions](https://www.nuget.org/packages/Filin.Abstractions) | [![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions) | Базовые примитивы, атрибуты, интерфейсы и source generator. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-реализация `IEventStore` для Filin. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-реализация `IProjectionStore` для Filin. |

## Обратная связь и участие

Filin распространяется как open source по [лицензии MIT](https://licenses.nuget.org/MIT). Сообщения об ошибках и pull requests приветствуются в [GitHub-репозитории](https://github.com/ppetukhov/filin).
