# Аренда велосипедов — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/BikeRental.md) | [Русский](BikeRental.md)

Реализация примера **Bike Rental** по спецификации [dcb.events/examples/bike-rental/](https://dcb.events/examples/bike-rental/) на библиотеке **Filin** с поддержкой **DCB**. Исходный код — в `playground/BikeRental`.

---

## 🎯 Задача

Правила аренды затрагивают несколько сущностей одновременно:

1. **Жизненный цикл велосипеда**: `Available` → `Rented` → `InRepair` → `Available`.
2. **Лимит аренды**: у участника одновременно не более **2 активных аренд**.
3. **Проверка владельца**: вернуть велосипед может только арендовавший его участник.
4. **Повреждённый возврат**: возврат повреждённого велосипеда должен атомарно переводить его в `InRepair` без промежуточного состояния доступности.

### Основная проблема:

Как проверить доступность `Bike` и число аренд `Member` при `RentBike`, не создавая монолитный aggregate root, не допуская гонок и не используя сложные компенсации?

---

## 🏛 Традиционные подходы

### 1. Монолитный `FleetAggregate`

Все велосипеды и участники в одном aggregate root. Каждая команда блокирует весь парк; параллельные запросы вызывают массу конфликтов.

### 2. Саги с eventual consistency

Отдельные `Bike` и `Member` с асинхронной компенсацией при превышении лимита. Плохой UX (подтверждение аренды отменяется позже) и риск реальных конфликтов.

### 3. Внешние блокировки БД

`SELECT FOR UPDATE` по read-таблицам нарушает изоляцию Event Sourcing и связывает логику с БД.

---

## ⚡ Подход Filin

Границы строятся динамически по тегам событий и команд.

### Ключевые концепции:

#### 1. Динамические границы по тегам

```csharp
public sealed partial record RentBike(
    [EventTag("bike")] BikeId BikeId,
    [EventTag("member")] MemberId MemberId) : ICommand<RentBikeState>;
```

При `RentBike` граница включает события `bike:{bikeId}` **и** `member:{memberId}`, не затрагивая остальных.

#### 2. Состояния и deciders

`RentBikeStateProjector` строит лёгкое состояние:

```csharp
public sealed record RentBikeState
{
    public BikeStatus Status { get; init; } = BikeStatus.Unknown;
    public int ActiveRentalsCount { get; init; }
}
```

Decider проверяет инварианты:

```csharp
public static DecideResult Decide(RentBike command, RentBikeState state)
{
    if (state.Status != BikeStatus.Available)
        return DomainErrors.Bike.NotAvailable(command.BikeId);

    if (state.ActiveRentalsCount >= MaxActiveRentals)
        return DomainErrors.Member.LimitReached(command.MemberId, MaxActiveRentals);

    return ToEvent(command);
}
```

#### 3. Атомарная запись нескольких событий

При возврате повреждённого велосипеда `ReturnBikeDecider` атомарно создаёт два события:

```csharp
var bikeReturnedEvent = new V1.BikeReturned(command.BikeId, command.MemberId).ToDcbEvent(command);
var bikeSentToRepairEvent = new V1.BikeSentToRepair(command.BikeId).ToDcbEvent(command);
return (bikeReturnedEvent, bikeSentToRepairEvent);
```

#### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

Проекторы не маскируют неожиданные события.

#### 5. Фабрика DomainErrors

Ошибки бизнес-правил возвращаются через `DecideResult`/`DomainErrors` и отображаются в HTTP `422` Problem Details.

---

## 🌐 REST API

- `POST /bike-rental/bikes` — добавить велосипед (`201 Created`)
- `GET /bike-rental/bikes/{bikeId}` — статус велосипеда (`200 OK`)
- `POST /bike-rental/bikes/{bikeId}/rent` — арендовать (`201 Created`)
- `POST /bike-rental/bikes/{bikeId}/return` — вернуть (`200 OK`)
- `POST /bike-rental/bikes/{bikeId}/send-to-repair` — отправить в ремонт (`200 OK`)
- `POST /bike-rental/bikes/{bikeId}/repair` — завершить ремонт (`200 OK`)
- `GET /bike-rental/members/{memberId}/rentals` — активные аренды участника (`200 OK`)

---

## 💡 Вывод

1. **Параллелизм**: независимые велосипеды и участники работают параллельно.
2. **Строгие инварианты**: лимит аренд и проверка владельца согласованы в динамической границе.
3. **Чистая логика**: deciders и projectors легко тестировать.
4. **Декларативные границы**: `[EventTag]` и `[QueryTagParameters]` заменяют блокировки.
