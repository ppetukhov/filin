# Защита от дублирования записей — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/PreventRecordDuplication.md) | [Русский](PreventRecordDuplication.md)

Реализация примера **Prevent Record Duplication** по спецификации [dcb.events/examples/prevent-record-duplication/](https://dcb.events/examples/prevent-record-duplication/) на **Filin** и **DCB**. Исходный код — в `playground/PreventRecordDuplication`.

---

## 🎯 Задача

В API, меняющих состояние, важна **идемпотентность**: таймауты, повторы клиента и сбои обработчиков легко приводят к дублирующим запросам.

### Основные сложности:

1. **Повторная отправка с клиента**: блокировка кнопки не защищает HTTP API и автоматические retry.
2. **Безопасность идентификаторов**: передача клиентских UUID для сущностей раскрывает внутреннюю идентификацию.
3. **Инфраструктура**: хранение временных токенов в Redis или таблицах требует очистки и фоновых задач.
4. **Идемпотентность реакций**: фоновые обработчики событий при перезапуске могут повторно породить реакцию.

### Основная проблема:

Как обеспечить идемпотентность команд и фоновых реакций, не раскрывая идентификаторы сущностей, не вводя внешние хранилища токенов и не засоряя историю агрегатов?

---

## 🏛 Традиционные подходы

### 1. Клиентские UUID

Клиент генерирует ID сущности и проверяет его существование. Это отдаёт внешнему коду контроль над идентичностью домена и создаёт риски безопасности.

### 2. Серверные токены в Redis с TTL

Требуется высокодоступный кэш и фоновая очистка миллионов токенов; растёт эксплуатационная сложность.

### 3. Уникальные индексы и блокировки БД

`SELECT FOR UPDATE` и `INSERT`-проверки нарушают изоляцию Event Sourcing и создают конкуренцию блокировок.

---

## ⚡ Подход Filin

### 1. Динамические границы по тегам

```csharp
public sealed partial record PlaceOrder(
    OrderId OrderId,
    [EventTag("idempotencyToken")] IdempotencyToken IdempotencyToken,
    string CustomerName) : ICommand<OrderPlacementState>;
```

Граница строится по тегу `idempotencyToken:{token}`: уникальность проверяется детерминированно, не блокируя другие заказы.

### 2. Состояние решения и decider

```csharp
public sealed record OrderPlacementState
{
    public bool IsTokenUsed { get; init; }
}
```

```csharp
[Decider]
public sealed class PlaceOrderDecider : IDecider<PlaceOrder, OrderPlacementState>
{
    public static DecideResult Decide(PlaceOrder command) =>
        new V1.OrderPlaced(command.OrderId, command.IdempotencyToken, command.CustomerName).ToDcbEvent(command);

    public static DecideResult Decide(PlaceOrder command, OrderPlacementState state) =>
        state.IsTokenUsed
            ? DomainErrors.Order.AlreadyPlaced(command.IdempotencyToken)
            : new V1.OrderPlaced(command.OrderId, command.IdempotencyToken, command.CustomerName).ToDcbEvent(command);
}
```

### 3. Идемпотентность реакций

Если фоновый обработчик реагирует на событие и создаёт новое, сбой перед сохранением прогресса может привести к повторной обработке. Для этого используется детерминированный токен реакции:

- **Производный токен**: `reaction:{handlerName}:{sequencePosition}`.
- **Изоляция обработчиков**: имя обработчика в токене не мешает другим обработчикам того же события.
- **Порядок проверки**: уникальность токена проверяется до доменных правил, чтобы повтор после сбоя безопасно пропускался.

```csharp
var reactionToken = new IdempotencyToken($"reaction:{handlerName}:{sequencePosition}");
```

### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

### 5. Фабрика DomainErrors

```csharp
public static class DomainErrors
{
    public static class Order
    {
        public static DecideResult AlreadyPlaced(IdempotencyToken idempotencyToken) =>
            ("IDEMPOTENCY_TOKEN_ALREADY_USED", $"Order was already placed with idempotency token '{idempotencyToken}'.");
    }
}
```

### 6. In-memory проекторы

`OrderPlacementStateProjector` (0 или 1 событие `pOrderPlaced` на idempotency token) и `OrderViewProjector` (одно событие `pOrderPlaced` на заказ) помечены `InMemoryOnly = true`. Переиграть эти небольшие наборы событий дешевле, чем делать round-trip в projection store; агрегированный список заказов остаётся персистентным, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /prevent-record-duplication/orders` — список заказов (`200 OK`)
- `POST /prevent-record-duplication/orders` — создать заказ с токеном идемпотентности (`201 CreatedAtRoute`)
- `GET /prevent-record-duplication/orders/{orderId}` — детали заказа (`200 OK` или `404 Not Found`)

---

## 💡 Вывод

1. **Технические ограничения наравне с бизнес-правилами**: уникальность токенов и идемпотентность реакций без загрязнения агрегатов.
2. **Защита от случайных повторов**: паттерн рассчитан на повторные отправки и сетевые retry (для антифрода и короткоживущих кодов см. [Opt-In Token](https://dcb.events/examples/opt-in-token/)).
3. **Без инфраструктуры**: не нужны Redis, таблицы токенов и фоновые TTL-задачи.
4. **Идемпотентность реакций**: детерминированные токены `reaction:{handler}:{sequencePosition}` помогают восстанавливаться после сбоев.
5. **Чистый и тестируемый дизайн**: deciders и projectors остаются чистыми функциями.
