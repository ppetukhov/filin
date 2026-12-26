# Библиотечные выдачи — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/LibraryLoans.md) | [Русский](LibraryLoans.md)

Реализация примера **Library Loans** по спецификации [dcb.events/examples/library-loans/](https://dcb.events/examples/library-loans/) на **Filin** и **DCB**. Исходный код — в `playground/LibraryLoans`.

---

## 🎯 Задача

Правила библиотеки одновременно затрагивают `Copy`, `Book` и `Member`:

1. **Лимит выдач**: экземпляр можно выдать, только если он доступен; участник может держать не более **3 активных экземпляров**.
2. **Продление**: не более **2 продлений**, если участник **не заблокирован** и у книги **нет активных резерваций**.
3. **Цепочка чтений**: при сканировании штрихкода экземпляра известен только `CopyId`; `MemberId` и `BookId` нужно определить по состоянию экземпляра, прежде чем проверять блокировку и резервации.
4. **Резервации**: резервируется произведение (`BookId`), а не физический экземпляр (`CopyId`). Отмена резервации сразу снимает запрет на продление.

### Основная проблема:

Как при `RenewLoan` строго согласовать доступность `Copy`, лимит и блокировку `Member` и резервации `Book`, не создавая монолитный aggregate, не допуская гонок и не используя компенсации?

---

## 🏛 Традиционные подходы

### 1. `CopyAggregate` + read model

Проверка блокировки и резерваций по read model допускает гонки из-за задержки eventual consistency.

### 2. Монолитный `BookAggregate` / `LibraryAggregate`

Все экземпляры, резервации и выдачи конкурируют за один поток; при этом блокировка участника выходит за границу `BookAggregate`.

### 3. Компенсирующие действия

Продление подтверждается сразу и отменяется позже при нарушении правил. Сложно и плохо для пользователя.

---

## ⚡ Подход Filin

### 1. Динамические границы и цепочка чтений

```csharp
public sealed partial record RenewLoan(
    [EventTag("copy")] CopyId CopyId,
    [EventTag("member")] MemberId MemberId,
    [EventTag("book")] BookId BookId,
    DateTimeOffset Now,
    int Days) : ICommand<RenewLoanState>;
```

Сначала Filin определяет по состоянию экземпляра `BorrowerId` и `BookId`, затем строит единую границу с тегами `copy:{copyId}`, `member:{memberId}` **и** `book:{bookId}`.

### 2. Состояние решения и decider

```csharp
public sealed record RenewLoanState
{
    public BookId? BookId { get; init; }
    public MemberId? BorrowerId { get; init; }
    public int RenewalCount { get; init; }
    public bool IsBorrowerSuspended { get; init; }
    public bool HasBookReservations { get; init; }
    public DateOnly? DueDate { get; init; }
}
```

```csharp
public static DecideResult Decide(RenewLoan command, RenewLoanState state)
{
    if (state.BorrowerId is null)
        return DomainErrors.Copy.NotLent(command.CopyId);

    if (state.RenewalCount >= MaxRenewals)
        return DomainErrors.Loan.AlreadyRenewedTwice(command.CopyId);

    if (state.IsBorrowerSuspended)
        return DomainErrors.Member.IsSuspended(state.BorrowerId.Value);

    if (state.HasBookReservations && state.BookId is not null)
        return DomainErrors.Book.IsReserved(state.BookId.Value);

    var baseDate = state.DueDate ?? DateOnly.FromDateTime(command.Now.UtcDateTime);
    var newDueDate = baseDate.AddDays(command.Days);

    return new V1.LoanRenewed(command.CopyId, newDueDate).ToDcbEvent(command);
}
```

### 3. Мультитеговые проекторы

```csharp
[Projector("RenewLoanStateProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters(1, "copy")]
[QueryEventTypes(2, "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(2, "member")]
[QueryEventTypes(3, "BookReserved", "ReservationCancelled")]
[QueryTagParameters(3, "book")]
```

### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

### 5. Фабрика DomainErrors

Ошибки возвращаются через `DecideResult`/`DomainErrors` и отображаются в HTTP `422` Problem Details.

### 6. In-memory проекторы

`AddCopyStateProjector` (одно событие `CopyAddedToCatalog`) и `MemberStatusStateProjector` (редкие события `MemberSuspended`/`MemberReinstated`) помечены `InMemoryOnly = true`. Их крошечные наборы событий дешевле переиграть, чем загружать и сохранять в `IProjectionStore`; более крупные проекции копий, книг и участников остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /library-loans/copies` — все экземпляры (`200 OK`)
- `POST /library-loans/copies` — добавить экземпляр (`201 Created`)
- `GET /library-loans/copies/{copyId}` — экземпляр по штрихкоду (`200 OK`)
- `PUT /library-loans/copies/{copyId}/loan` — выдать экземпляр (`200 OK`)
- `DELETE /library-loans/copies/{copyId}/loan` — вернуть экземпляр (`204 No Content`)
- `PATCH /library-loans/copies/{copyId}/loan` — продлить выдачу (`200 OK`)
- `GET /library-loans/books` — книги и активные резервации (`200 OK`)
- `GET /library-loans/books/{bookId}` — детали книги (`200 OK`)
- `PUT /library-loans/books/{bookId}/reservations/{memberId}` — зарезервировать книгу (`201 Created`)
- `DELETE /library-loans/books/{bookId}/reservations/{memberId}` — отменить резервацию (`200 OK`)
- `GET /library-loans/members` — участники (`200 OK`)
- `GET /library-loans/members/{memberId}` — данные участника и активные выдачи (`200 OK`)
- `PUT /library-loans/members/{memberId}/suspension` — изменить блокировку (`200 OK`)

---

## 💡 Вывод

1. **Параллелизм**: независимые экземпляры, книги и участники не блокируют друг друга.
2. **Цепочка чтений**: команда определяет `BorrowerId` и `BookId` по состоянию, сохраняя атомарную границу.
3. **Строгие инварианты**: лимит 3 экземпляра, 2 продления, блокировка и резервации согласованы.
4. **Чистая логика**: deciders и projectors тестируемы как чистые функции.
5. **Декларативные границы**: теги и `[QueryTagParameters]` заменяют блокировки.
