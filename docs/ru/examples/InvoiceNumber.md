# Номер счёта — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/InvoiceNumber.md) | [Русский](InvoiceNumber.md)

Реализация примера **Invoice Number** по спецификации [dcb.events/examples/invoice-number/](https://dcb.events/examples/invoice-number/) на **Filin** и **DCB**. Исходный код — в `playground/InvoiceNumber`.

---

## 🎯 Задача

В финансовых системах номера счетов должны образовывать **непрерывную последовательность без пропусков** (1, 2, 3, ...):

1. **Строгая монотонность**: следующий счёт в серии получает ровно `N + 1`, где `N` — максимальный предыдущий номер.
2. **Без пропусков**: пропущенные номера нарушают требования аудита и налогового учёта.
3. **Уникальность**: у каждого счёта уникальный `InvoiceId`; повторные запросы отклоняются атомарно.

### Основная проблема:

Как выдавать строгие номера без пропусков при параллельных запросах, не создавая глобальный aggregate root или блокировку БД, не теряя номера при откате транзакций и не используя внешние auto-increment счётчики?

---

## 🏛 Традиционные подходы

### 1. Глобальный aggregate / блокировка одного потока

Все команды проходят через `InvoiceSequenceAggregate` или `SELECT FOR UPDATE`. Высокая конкуренция и резкое падение пропускной способности.

### 2. SQL `AUTO_INCREMENT` / `SEQUENCE`

Откаты транзакций оставляют постоянные пропуски, что нарушает требования непрерывности; кроме того, логика решений выходит за пределы Event Sourcing.

### 3. Асинхронное резервирование блоков

При падении worker'а заранее выделенные номера теряются и образуют разрывы.

---

## ⚡ Подход Filin

### 1. Динамические границы по тегам

```csharp
public sealed partial record CreateInvoice(
    [EventTag("invoice")] InvoiceId InvoiceId,
    [EventTag("series")] SeriesId SeriesId,
    string CustomerName,
    decimal Amount) : ICommand<CreateInvoiceState>;
```

Граница включает события `invoice:{invoiceId}` **и** `series:{seriesId}`. Независимые серии работают параллельно.

### 2. Состояние решения и decider

```csharp
public sealed record CreateInvoiceState
{
    public ImmutableHashSet<InvoiceId> ExistingInvoiceIds { get; init; } = ImmutableHashSet<InvoiceId>.Empty;
    public int CurrentMaxNumber { get; init; }

    public bool HasInvoice(InvoiceId invoiceId) => ExistingInvoiceIds.Contains(invoiceId);
    public int NextNumber => CurrentMaxNumber + 1;
}
```

```csharp
public static DecideResult Decide(CreateInvoice command, CreateInvoiceState state)
{
    if (state.HasInvoice(command.InvoiceId))
        return DomainErrors.Invoice.AlreadyExists(command.InvoiceId);

    if (command.Amount <= 0)
        return DomainErrors.Invoice.InvalidAmount(command.Amount);

    return new V1.InvoiceCreated(
        command.InvoiceId,
        command.SeriesId,
        state.NextNumber,
        command.CustomerName,
        command.Amount).ToDcbEvent(command);
}
```

### 3. Оптимизированная загрузка последовательности

Для определения следующего номера (`CurrentMaxNumber + 1`) достаточно последнего подходящего события `InvoiceCreated` или снимка состояния; хранилище может читать поток с конца, обеспечивая $O(1)$ на серию.

### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

### 5. Фабрика DomainErrors

Нарушения правил возвращаются через `DecideResult`/`DomainErrors` и отображаются в HTTP `422` Problem Details.

### 6. In-memory проекторы

`InvoiceViewProjector` помечен `InMemoryOnly = true`, потому что представление счёта строится из одного события `InvoiceCreated`. Переиграть его дешевле, чем делать round-trip в projection store; состояние последовательности серии и список счетов остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `POST /invoicing/invoices` — выставить счёт со следующим номером (`201 Created`)
- `GET /invoicing/invoices` — список счетов (`200 OK`)
- `GET /invoicing/invoices/{invoiceId}` — детали счёта (`200 OK`)

---

## 💡 Вывод

1. **Параллелизм и изоляция серий**: независимые серии (регионы, финансовые годы) не блокируют друг друга.
2. **Непрерывность**: гарантируется строгая последовательность 1, 2, 3...
3. **Чистая логика**: deciders и projectors — чистые функции.
4. **Декларативные границы**: `[EventTag]` и `[QueryTagParameters]` заменяют блокировки.
