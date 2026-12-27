# Архитектура

[English](../en/architecture.md) | [Русский](architecture.md)

Filin — это framework для Event Sourcing, построенный вокруг **Dynamic Consistency Boundaries (DCB)**. Вместо фиксированных aggregate roots команда объявляет теги, задающие её границу согласованности, а framework загружает только события, соответствующие этим тегам.

## Основные концепции

- **Тип события и теги**: у каждого события есть стабильное имя типа (`[EventType]`) и набор тегов (`[EventTag]`). Теги индексируются и используются для запросов и условий оптимистической блокировки.
- **Глобальный порядок**: PostgreSQL event store присваивает каждому событию строго монотонную глобальную позицию. Единая последовательность обеспечивает полный порядок; индексы по типам и тегам производны от журнала.
- **Команды**: `ICommand<TState>` объявляет тип состояния решения и параметры тегов. Source generator генерирует `GetTags()` для `partial`-команд.
- **Deciders**: `IDecider<TCommand, TState>` содержит чистую проверку инвариантов. `Decide(command)` обрабатывает случай «событий ещё нет», `Decide(command, state)` — существующую проекцию.
- **Projectors**: `IProjector<TState>` объявляет метаданные запроса (`[Projector]`, `[QueryEventTypes]`, `[QueryTagParameters]`, при необходимости `From`) и сворачивает события в состояние. `[Projector(..., InMemoryOnly = true)]` отключает сохранение проекции в `IProjectionStore` и доступен как сгенерированное статическое свойство `IProjector<TState>.InMemoryOnly` рядом с `ProjectorId`.
- **Составные проекторы**: `IChainedProjector<TState> : IProjector<TState>` объединяет независимые проекторы стадий, объявленные через `[ChainedProjector]`, `[ChainStage]` и `[ChainStageTag]`. Теги запроса последующих стадий могут выводиться из состояния более ранних стадий. Полный контракт, глоссарий и ограничения — в [Цепочках чтений](chained-reads.md).
- **Чтение с checkpoint**: `IEventStore.ReadWithCheckpointAsync(query, after, cancellationToken)` возвращает материализованный `ReadResult(Events, Checkpoint)`, где checkpoint — глобальная голова журнала из того же согласованного снимка. Цепочки чтений используют его для раннего обнаружения конфликтов и построения условий записи.
- **Queries**: `IQuery<TProjection>` использует тот же конвейер проекций (включая составные проекторы) без decider и без записи событий.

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

### Жизненный цикл команды с цепочкой чтений

Команда с цепочкой чтений начинает с корневых стадий, зависящих от тегов команды, и выводит дополнительные запросы стадий из составного состояния, пока какая-либо стадия не перестанет добавлять новые элементы запроса:

```mermaid
sequenceDiagram
  autonumber
  actor Client
  participant Med as IMediator
  participant SM as StateManager
  participant Proj as Составной проектор
  participant EventStore as IEventStore
  participant Dec as Decider

  Client->>Med: ExecuteAsync(command)
  loop Повтор при конфликте (максимум 10 попыток)
    Med->>SM: LoadStateAsync(теги команды)
    loop До неподвижной точки (максимум 32 итерации расширения)
      SM->>Proj: GetStageQuery(stage, теги команды, составное состояние)
      SM->>EventStore: ReadWithCheckpointAsync(запрос стадии, default)
      EventStore-->>SM: Материализованные события + checkpoint
      SM->>SM: Зафиксировать первый checkpoint / обнаружить ранний конфликт / слить буфер / перепроецировать стадию
    end
    alt Ранний конфликт
      SM-->>Med: IsChainConflict (без состояния)
      Note over Med: Повтор без decider и записи
    else Без раннего конфликта
      SM-->>Med: Составное состояние + накопленный запрос + highWatermark
      Med->>Dec: Decide(command) или Decide(command, state)
      Dec-->>Med: События или доменная ошибка
      Med->>EventStore: AppendAsync(события, AppendCondition(накопленный запрос, highWatermark))
      EventStore-->>Med: Конфликт или запись выполнена
    end
  end
```

Важные детали реализации для цепочек:

- **Состояние цепочки никогда не сохраняется и не кэшируется.** Цепочный путь в `StateManager.LoadStateAsync` обходит `LRUCache` и `IProjectionStore`. Сгенерированные дескрипторы цепочек всегда имеют `InMemoryOnly = true`. События стадий всегда читаются через `ReadWithCheckpointAsync`; составное состояние и состояния стадий не сохраняются.
- **Отдельные буферы стадий.** Каждая стадия хранит собственный монотонный буфер, упорядоченный по `EventPosition`, и игнорирует повторяющиеся позиции внутри стадии. Когда накопленный запрос стадии растёт, стадия перечитывается с начала журнала, новые события сливаются и дедуплицируются, а состояние стадии перепроецируется из полного упорядоченного буфера.
- **Накопленный запрос только растёт.** Попытка хранит объединение всех запросов, прочитанных всеми стадиями, и никогда не удаляет элементы. Этот же запрос используется как `AppendCondition.FailIfEventsMatch`.
- **Неподвижная точка и лимит стадий.** Загрузка останавливается, когда полный проход по всем стадиям не добавляет новых элементов запроса. Если после 32 итераций расширения всё ещё нужен новый проход, выбрасывается `MediatorException` (`Chained read exceeded the maximum stage limit of 32.`).
- **Ранние конфликты пропускают decider.** Первое чтение попытки команды задаёт `highWatermark = checkpoint`. Любое последующее чтение, вернувшее событие с `Position > highWatermark`, прерывает цепочку как ранний конфликт без состояния; `CommandHandler` повторяет команду в том же ограниченном цикле конфликтов (максимум 10 конфликтов, `MediatorException("Too many conflicts")`) со свежими буферами стадий. Ранние конфликты и конфликты записи используют один счётчик.
- **Итоговое условие записи.** Команды с цепочкой чтений записывают с `FailIfEventsMatch = accumulatedQuery` и `After = highWatermark` как для одного события, так и для набора. Обычные команды сохраняют `GetQuery(tags)` и `metadata.Position`.
- **Fallback decider для составного состояния.** Состояния стадий nullable. Когда все состояния стадий равны null, составное состояние равно null и вызывается `Decide(command)`; иначе `Decide(command, state)` получает составное состояние с null-подсостояниями для пустых стадий.
- **Разрешение выводимых стадий.** `GetStageQuery` возвращает пустой запрос, когда аргумент составного состояния равен null; если составное состояние существует, но состояние исходной стадии или nullable-скаляр равен null (либо коллекция пуста), опускаются только элементы запроса, зависящие от отсутствующего значения (независимые элементы остаются, а запрос пуст, когда не осталось элементов). Разветвление создаёт один элемент запроса на значение коллекции, по-прежнему свёртывая все подходящие события в одно состояние стадии, а сгенерированные элементы никогда не теряют обязательные теги.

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

Цепочные запросы (`IQuery<TProjection>`) используют тот же цикл цепочной загрузки через `StateManager`, включая выводимые стадии и разветвление, но не фиксируют high watermark, не обнаруживают ранние конфликты и ничего не записывают. Позиция в метаданных запроса — последняя позиция среди загруженных событий стадий, а составное состояние равно `null`, если ни одна стадия не нашла событий.

## Компромиссы согласованности и развёртывания

- **Единый логический писатель на bounded context**: Filin рассчитан на одного логического писателя (один узел или active-passive). PostgreSQL сериализует добавления и проверку оптимистической блокировки по глобальному журналу.
- **Без горизонтального шардирования записи**: если запись нужно шардировать на независимые кластеры, Filin не подходит; DCB опирается на единый монотонный глобальный порядок.
- **Для встроенных хранилищ требуется PostgreSQL**: `Filin.EventStore.Postgres` требует PostgreSQL с `pg_cron` для обслуживания партиций. `Filin.ProjectionStore.AdoNet` сейчас поддерживает только инвариант `Npgsql` (PostgreSQL).
- **Снимки проекций в итоге согласованы**: снимки — оптимизация. Потеря снимка или ошибка фонового сохранения приводит лишь к более медленному воспроизведению из журнала при следующем обращении.
- **Цепочки чтений — это несколько снимков с одной границей**: каждое чтение стадии и чтение checkpoint согласованы внутри своего снимка, а вся цепочка проверяется объединением накопленных запросов с `After = highWatermark` и ранним обнаружением конфликтов при последующих чтениях. Конкурентное событие, подходящее под любой прочитанный запрос и добавленное после checkpoint первого чтения, либо прерывает загрузку раньше (без decider и записи), либо вызывает конфликт записи и повтор. Состояние цепочки переигрывается в каждой попытке вместо загрузки из снимков, что обменивает стоимость чтения на простую инвалидацию.
