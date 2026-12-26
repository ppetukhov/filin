# Filin.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.ru.md)

## О пакете

`Filin.Abstractions` содержит базовые интерфейсы, примитивы, атрибуты аннотаций и инкрементальный source generator для **Filin Event Sourcing framework** с нативной поддержкой **Dynamic Consistency Boundaries (DCB)**. Эти контракты реализуются пакетом `Filin` и его провайдерами.

Встроенный source generator анализирует атрибуты на событиях, командах, запросах, проекторах и deciders и генерирует шаблонный код, например `GetTags()` и `ToDcbEvent()`. Типы, участвующие в генерации, должны быть объявлены как `partial`.

## Ключевые возможности

* Определяет `IMediator`, `ICommand<TState>`, `IQuery<TProjection>`, `IProjector<TState>`, `IDecider<TCommand, TState>`, `IEventStore`, `IProjectionStore` и связанные примитивы.
* Определяет атрибуты `[EventType]`, `[EventTag]`, `[QueryEventTypes]`, `[QueryTagParameters]`, `[QueryTags]`, `[Projector]` и `[Decider]`.
* Предоставляет примитивы DCB: `DcbQuery`, `EventType`, `Tag`, `EventPosition`, `DcbEvent` и `DecideResult`.
* Поставляет source generator как analyzer внутри этого пакета (это не отдельный NuGet-пакет).

## Использование

```csharp
using Filin;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("CourseCreated")]
        public sealed record CourseCreated([EventTag("course")] Guid CourseId, string Name);
    }
}

public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    string Name) : ICommand<CourseNameState>;
```

Сгенерированный `GetTags()` у `CreateCourse` формирует набор тегов из `[EventTag]`; `ToDcbEvent(command.GetTags())` превращает событие в `DcbEvent` с этими тегами.

Для проекторов генератор создаёт статические члены `ProjectorId` и `InMemoryOnly`. Укажите `[Projector("Orders", InMemoryOnly = true)]`, чтобы проекция хранилась только в памяти и не загружалась/не сохранялась в `IProjectionStore`; in-memory кэш и пересборка из событий продолжают работать.

## Основные типы

* `Filin.IMediator`
* `Filin.ICommand<TState>`
* `Filin.IQuery<TProjection>`
* `Filin.IProjector<TState>`
* `Filin.IDecider<TCommand, TState>`
* `Filin.Storage.IEventStore`
* `Filin.Storage.IProjectionStore`
* `Filin.EventTypeAttribute`, `Filin.EventTagAttribute`, `Filin.QueryEventTypesAttribute`, `Filin.QueryTagParametersAttribute`, `Filin.QueryTagsAttribute`, `Filin.ProjectorAttribute`, `Filin.DeciderAttribute`
* `Filin.DcbQuery`, `Filin.EventType`, `Filin.Tag`, `Filin.EventPosition`

## Дополнительная документация

* [Filin framework](https://github.com/ppetukhov/filin)
* [Начало работы](https://github.com/ppetukhov/filin/blob/main/docs/ru/getting-started.md)
* [Архитектура](https://github.com/ppetukhov/filin/blob/main/docs/ru/architecture.md)
* [DCB Specification](https://dcb.events/specification/)

## Связанные пакеты

| Пакет | Версия | Описание |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Реализация медиатора и JSON-сериализатор хранилища. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-реализация `IEventStore` для Filin. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-реализация `IProjectionStore` для Filin. |

## Обратная связь и участие

Filin.Abstractions распространяется как open source по [лицензии MIT](https://licenses.nuget.org/MIT). Сообщения об ошибках и pull requests приветствуются в [GitHub-репозитории](https://github.com/ppetukhov/filin).
