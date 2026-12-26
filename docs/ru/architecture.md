# Архитектура

[English](../en/architecture.md) | [Русский](architecture.md)

Filin — это framework для Event Sourcing, построенный вокруг **Dynamic Consistency Boundaries (DCB)**. Вместо фиксированных aggregate roots команда объявляет теги, задающие её границу согласованности, а framework загружает только события, соответствующие этим тегам.

## Основные концепции

- **Тип события и теги**: у каждого события есть стабильное имя типа (`[EventType]`) и набор тегов (`[EventTag]`). Теги индексируются и используются для запросов и условий оптимистической блокировки.
- **Глобальный порядок**: PostgreSQL event store присваивает каждому событию строго монотонную глобальную позицию. Единая последовательность обеспечивает полный порядок; индексы по типам и тегам производны от журнала.
- **Команды**: `ICommand<TState>` объявляет тип состояния решения и параметры тегов. Source generator генерирует `GetTags()` для `partial`-команд.
- **Deciders**: `IDecider<TCommand, TState>` содержит чистую проверку инвариантов. `Decide(command)` обрабатывает случай «событий ещё нет», `Decide(command, state)` — существующую проекцию.
- **Projectors**: `IProjector<TState>` объявляет метаданные запроса (`[Projector]`, `[QueryEventTypes]`, `[QueryTagParameters]`, при необходимости `From`) и сворачивает события в состояние. `[Projector(..., InMemoryOnly = true)]` отключает сохранение проекции в `IProjectionStore` и доступен как сгенерированное статическое свойство `IProjector<TState>.InMemoryOnly` рядом с `ProjectorId`.
- **Queries**: `IQuery<TProjection>` использует тот же конвейер проекций без decider и без записи событий.

## Жизненный цикл команды

```mermaid
sequenceDiagram
  autonumber
  actor Client
  participant Med as IMediator
  participant Store as IProjectionStore
  participant Proj as Projector
  participant Dec as Decider
  participant EventStore as IEventStore

  Client->>Med: ExecuteAsync(command)
  loop Retry on concurrency conflict (max 10 attempts)
    Med->>Proj: GetQuery(tags) / GetProjectionId(tags)
    Proj-->>Med: DcbQuery + ProjectionId
    Med->>Store: LoadAsync(projectionId)
    alt Snapshot found
      Store-->>Med: Projection + position
      Med->>EventStore: ReadAsync(query, position)
      EventStore-->>Med: New events
      Med->>Proj: Project(existingState, events)
    else No snapshot
      Store-->>Med: null
      Med->>EventStore: ReadAsync(query, default position)
      EventStore-->>Med: Matching events
      Med->>Proj: Project(events)
    end
    Med->>Dec: Decide(command) or Decide(command, state)
    alt Domain invariant fails
      Dec-->>Med: DecideResult failure
      Med-->>Client: ExecuteResult with IsSuccess = false
    else Success
      Dec-->>Med: One or more DcbEvent items
      Med->>EventStore: AppendAsync(events, AppendCondition(query, position))
      alt Concurrency conflict
        EventStore-->>Med: Conflict
        Note over Med: Reload state and retry, after 10 conflicts throws MediatorException
      else Appended
        EventStore-->>Med: New global positions
        Med->>Proj: Project(state, appended events)
        Med->>Med: Update in-memory projection cache
        Med-->>Client: ExecuteResult with new state
        Med-->>Store: SaveAsync (batched in background)
      end
    end
  end
```

Важные детали реализации:

- **Повторы при конфликтах ограничены.** `CommandHandler` повторяет попытки до `MAX_CONFLICTS_COUNT = 10`; после этого выбрасывается `MediatorException("Too many conflicts")`.
- **Сохранение проекций асинхронное и пакетное.** После успешной записи медиатор применяет события к проекции и сразу обновляет in-memory `LRUCache`. `SaveProjectionBlock` накапливает проекции (размер батча 10 или сброс каждые 5 секунд) и вызывает `IProjectionStore.SaveAsync`. Ошибки логируются через `Filin.SaveProjectionBlock` и не возвращаются вызывающему; проекцию всегда можно пересобрать из журнала событий.
- **In-memory проекторы не обращаются к `IProjectionStore`.** При `InMemoryOnly = true` в `[Projector]` `StateManager` не вызывает `LoadAsync` и `SaveAsync` для этой проекции: при промахе кэша состояние пересобирается из журнала событий, а обновления остаются в in-memory `LRUCache`. Существующие строки в projection store игнорируются (не удаляются), а `ClearAsync` ядром не вызывается. Если все проекторы in-memory, `IProjectionStore` и `AddProjectionStoreAdoNet()` можно не подключать.
- **Доменные ошибки — это результат, а не исключение.** Нарушение инварианта возвращает `ExecuteResult<TState>` с `IsFailure = true`. Инфраструктурные сбои (event store, projection store, projector, mediator) — исключения. Исключение decider перехватывается конвейером и приводит к faulted task.
- **Fallback decider.** Если состояния нет, вызывается только `Decide(command)`. Если состояние есть — только `Decide(command, state)`.

## Жизненный цикл запроса

```mermaid
sequenceDiagram
  autonumber
  actor Client
  participant Med as IMediator
  participant Store as IProjectionStore
  participant Proj as Projector
  participant EventStore as IEventStore

  Client->>Med: QueryAsync(query)
  Med->>Proj: GetQuery(tags) / GetProjectionId(tags)
  Med->>Store: LoadAsync(projectionId)
  alt Snapshot found
    Store-->>Med: Projection + position
    Med->>EventStore: ReadAsync(query, position)
    EventStore-->>Med: New events
    Med->>Proj: Project(existingState, events)
  else No snapshot
    Store-->>Med: null
    Med->>EventStore: ReadAsync(query, default position)
    EventStore-->>Med: Matching events
    Med->>Proj: Project(events)
  end
  Med-->>Store: SaveAsync (batched in background)
  Med-->>Client: Projection or null
```

## Компромиссы согласованности и развёртывания

- **Единый логический писатель на bounded context**: Filin рассчитан на одного логического писателя (один узел или active-passive). PostgreSQL сериализует добавления и проверку оптимистической блокировки по глобальному журналу.
- **Без горизонтального шардирования записи**: если запись нужно шардировать на независимые кластеры, Filin не подходит; DCB опирается на единый монотонный глобальный порядок.
- **Для встроенных хранилищ требуется PostgreSQL**: `Filin.EventStore.Postgres` требует PostgreSQL с `pg_cron` для обслуживания партиций. `Filin.ProjectionStore.AdoNet` сейчас поддерживает только инвариант `Npgsql` (PostgreSQL).
- **Снимки проекций в итоге согласованы**: снимки — оптимизация. Потеря снимка или ошибка фонового сохранения приводит лишь к более медленному воспроизведению из журнала при следующем обращении.
