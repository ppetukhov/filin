# Filin.Abstractions

[![NuGet](https://img.shields.io/nuget/v/Filin.Abstractions.svg)](https://www.nuget.org/packages/Filin.Abstractions)

[English](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.md) | [Русский](https://github.com/ppetukhov/filin/blob/main/src/Filin.Abstractions/src/README.ru.md)

## О пакете

`Filin.Abstractions` содержит базовые интерфейсы, примитивы, атрибуты аннотаций и инкрементальный source generator для **Filin Event Sourcing framework** с нативной поддержкой **Dynamic Consistency Boundaries (DCB)**. Эти контракты реализуются пакетом `Filin` и его провайдерами.

Встроенный source generator анализирует атрибуты на событиях, командах, запросах, проекторах, составных проекторах и deciders и генерирует шаблонный код, например `GetTags()`, `ToDcbEvent()`, `ProjectorId`, члены дескрипторов цепочек и регистрацию в type manifest. Типы, участвующие в генерации, должны быть объявлены как `partial`.

## Ключевые возможности

* Определяет `IMediator`, `ICommand<TState>`, `IQuery<TProjection>`, `IProjector<TState>`, `IChainedProjector<TState>`, `IDecider<TCommand, TState>`, `IEventStore`, `IProjectionStore` и связанные примитивы.
* Определяет атрибуты `[EventType]`, `[EventTag]`, `[QueryEventTypes]`, `[QueryTagParameters]`, `[QueryTags]`, `[Projector]`, `[ChainedProjector]`, `[ChainStage]`, `[ChainStageTag]` и `[Decider]`.
* Предоставляет примитивы DCB: `DcbQuery`, `EventType`, `Tag`, `EventPosition`, `DcbEvent`, `ReadResult` и `DecideResult`.
* Включает контракты цепочек чтений: `IEventStore.ReadWithCheckpointAsync(query, after, cancellationToken)` возвращает материализованные события и глобальный `Checkpoint` журнала из одного согласованного снимка, а генератор создаёт дескрипторы цепочек, построители запросов стадий, диспетчеризацию `Project` составного состояния и регистрацию в manifest для типов `[ChainedProjector]`.
* Включает анализаторы Roslyn для объявлений составных проекторов и источников тегов (`FILIN206`, `FILIN207`, `FILIN208`) и адаптированные правила проекторов/тегов (`FILIN203`, `FILIN204`, `FILIN205`, `FILIN401`, `FILIN403`, `FILIN404`, `FILIN501`).
* Поставляет source generator и code fixes как analyzers внутри этого пакета (это не отдельные NuGet-пакеты).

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

Цепочки чтений объединяют независимые проекторы стадий в составное состояние. `partial`-дескриптор реализует `IChainedProjector<TState>` и объявляет стадии и источники тегов атрибутами:

```csharp
[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
```

Генератор создаёт для дескрипторов цепочек `ChainStageCount`, `GetStageQuery(int stage, Tags commandTags, TState? state)`, `GetQuery`, `GetProjectionId`, перегрузки `Project` с диспетчеризацией по стадиям и `InMemoryOnly => true`. `[ChainedProjector]` предоставляет только `Name` и `Version`; состояние цепочки никогда не сохраняется. Используйте `[ChainStageTag(stage, "param")]` для тегов из команды, `From` для переименования тега команды и `FromStage` + `FromState` для скалярных или коллекционных тегов, выводимых из состояния более ранней стадии.

## Основные типы

* `Filin.IMediator`
* `Filin.ICommand<TState>`
* `Filin.IQuery<TProjection>`
* `Filin.IProjector<TState>`
* `Filin.IChainedProjector<TState>`
* `Filin.IDecider<TCommand, TState>`
* `Filin.Storage.IEventStore` (включая `ReadWithCheckpointAsync`)
* `Filin.Storage.IProjectionStore`
* `Filin.Storage.ReadResult`
* `Filin.EventTypeAttribute`, `Filin.EventTagAttribute`, `Filin.QueryEventTypesAttribute`, `Filin.QueryTagParametersAttribute`, `Filin.QueryTagsAttribute`, `Filin.ProjectorAttribute`, `Filin.ChainedProjectorAttribute`, `Filin.ChainStageAttribute`, `Filin.ChainStageTagAttribute`, `Filin.DeciderAttribute`
* `Filin.DcbQuery`, `Filin.EventType`, `Filin.Tag`, `Filin.EventPosition`

## Дополнительная документация

* [Filin framework](https://github.com/ppetukhov/filin)
* [Начало работы](https://github.com/ppetukhov/filin/blob/main/docs/ru/getting-started.md)
* [Архитектура](https://github.com/ppetukhov/filin/blob/main/docs/ru/architecture.md)
* [Цепочки чтений](https://github.com/ppetukhov/filin/blob/main/docs/ru/chained-reads.md)
* [Правила анализатора](https://github.com/ppetukhov/filin/blob/main/docs/ru/analyzer-rules.md)
* [DCB Specification](https://dcb.events/specification/)

## Связанные пакеты

| Пакет | Версия | Описание |
| --------- | ------------- | ------------- |
| [Filin](https://www.nuget.org/packages/Filin) | [![NuGet](https://img.shields.io/nuget/v/Filin.svg)](https://www.nuget.org/packages/Filin) | Реализация медиатора и JSON-сериализатор хранилища. |
| [Filin.EventStore.Postgres](https://www.nuget.org/packages/Filin.EventStore.Postgres) | [![NuGet](https://img.shields.io/nuget/v/Filin.EventStore.Postgres.svg)](https://www.nuget.org/packages/Filin.EventStore.Postgres) | PostgreSQL-реализация `IEventStore` для Filin. |
| [Filin.ProjectionStore.AdoNet](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | [![NuGet](https://img.shields.io/nuget/v/Filin.ProjectionStore.AdoNet.svg)](https://www.nuget.org/packages/Filin.ProjectionStore.AdoNet) | ADO.NET-реализация `IProjectionStore` для Filin. |

## Обратная связь и участие

Filin.Abstractions распространяется как open source по [лицензии MIT](https://licenses.nuget.org/MIT). Сообщения об ошибках и pull requests приветствуются в [GitHub-репозитории](https://github.com/ppetukhov/filin).
