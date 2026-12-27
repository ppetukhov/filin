# Библиотечные выдачи — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/LibraryLoans.md) | [Русский](LibraryLoans.md)

Этот репозиторий содержит полную production-ready реализацию примера **Library Loans** по спецификации [dcb.events/examples/library-loans/](https://dcb.events/examples/library-loans/), выполненную на **Filin** и **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Задача

В системе библиотечных выдач бизнес-правила одновременно затрагивают несколько доменных сущностей (`Copy`, `Book`, `Member`):

1. **Лимиты выдачи**: физический экземпляр можно выдать, только если он доступен в каталоге, а участник может держать не более **3 активных экземпляров** одновременно.
2. **Ограничения продления**: выдачу можно продлить не более **2 раз**, если участник **не заблокирован** и у книги **нет активных резерваций**.
3. **Цепочка чтений**: при сканировании штрихкода экземпляра система получает только `CopyId`. Заёмщик (`MemberId`) и книга (`BookId`) должны быть динамически определены по состоянию экземпляра, прежде чем проверять блокировку и резервации.
4. **Резервации книг**: резервации оформляются на произведение (`BookId`), а не на физический экземпляр (`CopyId`). Отмена резервации сразу снимает запрет на продление для этой книги.

### Основная проблема в Event Sourcing и DDD

Как обеспечить строгую согласованность между несколькими сущностями (например, проверить доступность `Copy`, лимит выдач и блокировку `Member`, а также резервации `Book` при `RenewLoan`), не:
- создавая один огромный aggregate root (`LibraryAggregate` или `BookAggregate`) с сильной конкуренцией за блокировки;
- допуская гонки, когда заблокированный участник успешно продлевает выдачу или выдача продлевается при активной резервации;
- полагаясь на eventual consistency и сложные компенсирующие транзакции для отзыва неверных продлений.

---

## 🏛 Традиционные подходы

Исторически DDD-архитектуры решают инварианты между несколькими сущностями через один из трёх компромиссов.

### 1. Copy Aggregate с read model

- **Механизм**: `Copy` aggregate обрабатывает выдачи и продления, проверяя блокировку участника и резервации книги по read model.
- **Недостаток**: гонки из-за eventual consistency. Если участника заблокировали или книгу зарезервировали конкурентно, отставание read model позволяет продлению пройти и нарушить инвариант.

### 2. Монолитный Aggregate Root (`Book` или `Library`)

- **Механизм**: объединить все экземпляры, резервации и выдачи участников в один `BookAggregate` или `LibraryAggregate`.
- **Недостаток**: каждая выдача, возврат, продление и резервация популярной книги конкурируют за один поток событий; число конфликтов оптимистической блокировки резко растёт. При этом блокировка участника затрагивает разные книги и всё равно выходит за границу `BookAggregate`.

### 3. Eventual Consistency с компенсирующими действиями

- **Механизм**: разрешить `RenewLoan` сразу и отменять продление асинхронно при обнаружении нарушения правил.
- **Недостаток**: высокая операционная сложность, плохой UX (пользователю сообщили об успехе, затем отменили продление) и реальные конфликты политик.

---

## ⚡ Подход Filin (Dynamic Consistency Boundaries)

**Filin** решает эту задачу с помощью **Dynamic Consistency Boundaries (DCB)**: вместо фиксированных aggregate roots границы согласованности динамически строятся по тегам событий, назначенным командам и событиям.

### Ключевые концепции Filin

#### 1. Динамические границы и настоящая цепочка чтений

`RenewLoan` объявляет только тег экземпляра, известный по отсканированному штрихкоду; идентификаторы участника и книги выводятся цепочкой чтений:

```csharp
public sealed partial record RenewLoan(
    [EventTag("copy")] CopyId CopyId,
    DateTimeOffset Now,
    int Days) : ICommand<RenewLoanState>;
```

`RenewLoanStateProjector` — дескриптор составного проектора с тремя независимыми стадиями. Стадия 1 читает состояние выдачи экземпляра по `copy:{copyId}`; стадия 2 выводит `member:{borrowerId}` из `CopyLoanState.BorrowerId`; стадия 3 выводит `book:{bookId}` из `CopyLoanState.BookId`:

```csharp
public sealed record RenewLoanState
{
    public CopyLoanState? Copy { get; init; }
    public MemberStatusState? Member { get; init; }
    public ReserveBookState? Book { get; init; }
}

[ChainedProjector("RenewLoanStateProjector")]
[ChainStage(1, typeof(CopyLoanStateProjector), nameof(RenewLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(MemberStatusStateProjector), nameof(RenewLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(CopyLoanState.BorrowerId))]
[ChainStage(3, typeof(ReserveBookStateProjector), nameof(RenewLoanState.Book))]
[ChainStageTag(3, "book", FromStage = 1, FromState = nameof(CopyLoanState.BookId))]
sealed partial class RenewLoanStateProjector : IChainedProjector<RenewLoanState>;
```

При выполнении `RenewLoan` `StateManager` доводит стадии до неподвижной точки и собирает nullable-состояния стадий. `CommandHandler` выполняет запись с объединением всех накопленных запросов стадий (`copy`, выведенный `member`, выведенный `book`) и `After`, равным checkpoint первого чтения. Конкурентное событие, подходящее под любой из этих запросов и добавленное после checkpoint, либо прерывает загрузку раньше и повторяет попытку без запуска decider-а, либо приводит к конфликту при записи и повтору. Тело запроса содержит только `days`; вызывающий код никогда не передаёт идентификаторы участника и книги.

#### 2. Проекторы стадий и состояние решения

Каждая стадия — обычный проектор со своим состоянием:

- `CopyLoanStateProjector` проецирует события экземпляра в `CopyLoanState { BookId?, BorrowerId?, RenewalCount, DueDate? }`.
- `MemberStatusStateProjector` проецирует события блокировки участника в `MemberStatusState { IsSuspended }`.
- `ReserveBookStateProjector` проецирует события резерваций в `ReserveBookState { ReservingMemberIds }`.

Составное `RenewLoanState` хранится только в памяти на время попытки команды; дескрипторы цепочек генерируются с `InMemoryOnly = true` и обходят `IProjectionStore` и кэш проекций.

Decider детерминированно проверяет все инварианты. `Decide(command)` используется, только когда пусты все стадии (нет составного состояния); иначе `Decide(command, state)` обрабатывает nullable-подсостояния:

```csharp
public static DecideResult Decide(RenewLoan command) =>
    DomainErrors.Copy.NotLent(command.CopyId);

public static DecideResult Decide(RenewLoan command, RenewLoanState state)
{
    var copy = state.Copy;

    if (copy?.BorrowerId is not { } borrowerId)
    {
        return DomainErrors.Copy.NotLent(command.CopyId);
    }

    if (copy.RenewalCount >= MaxRenewals)
    {
        return DomainErrors.Loan.AlreadyRenewedTwice(command.CopyId);
    }

    if (state.Member?.IsSuspended == true)
    {
        return DomainErrors.Member.IsSuspended(borrowerId);
    }

    if (state.Book is { ReservingMemberIds.IsEmpty: false } && copy.BookId is { } bookId)
    {
        return DomainErrors.Book.IsReserved(bookId);
    }

    var baseDate = copy.DueDate ?? DateOnly.FromDateTime(command.Now.UtcDateTime);
    var newDueDate = baseDate.AddDays(command.Days);

    return new V1.LoanRenewed(command.CopyId, newDueDate).ToDcbEvent(command);
}
```

Поскольку web-эндпоинт больше не запрашивает экземпляр заранее, продление несуществующего или невыданного экземпляра возвращает `COPY_NOT_LENT` через fallback `Decide(command)`, а не `COPY_NOT_EXISTS`.

#### 3. Запросы проекторов стадий

Каждый проектор стадии владеет своим определением запроса и параметрами тегов; дескриптор цепочки лишь сопоставляет источники тегов этим параметрам:

```csharp
[Projector("CopyLoanStateProjector")]
[QueryEventTypes(1, "CopyAddedToCatalog", "CopyLent", "CopyReturned", "LoanRenewed")]
[QueryTagParameters(1, "copy")]
sealed partial class CopyLoanStateProjector : IProjector<CopyLoanState>;

[Projector("MemberStatusStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "MemberSuspended", "MemberReinstated")]
[QueryTagParameters(1, "member")]
sealed partial class MemberStatusStateProjector : IProjector<MemberStatusState>;

[Projector("ReserveBookStateProjector")]
[QueryEventTypes(1, "BookReserved", "ReservationCancelled")]
[QueryTagParameters(1, "book")]
sealed partial class ReserveBookStateProjector : IProjector<ReserveBookState>;
```

Дескрипторы цепочек автоматически регистрируются в сгенерированном type manifest под типом составного состояния; `Playground.Web` регистрирует сборку LibraryLoans через `AddTypeManifestAssembly`. Полный контракт, гарантии runtime и ограничения — в [руководстве по цепочкам чтений](../chained-reads.md).

#### 4. FailFast-проекторы

Все проекторы следуют принципу **FailFast**: при неизвестном или неожиданном типе события выбрасывается `UnexpectedEventTypeException`:

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. Фабрика DomainErrors

Нарушения бизнес-правил возвращают явные типизированные `DecideResult` через `DomainErrors`, которые напрямую отображаются в HTTP `422 Unprocessable Entity` ответы RFC 7807 `ProblemDetails`.

#### 6. In-memory проекторы

`AddCopyStateProjector` (одно событие `CopyAddedToCatalog`) и `MemberStatusStateProjector` (редкие события `MemberSuspended`/`MemberReinstated`) помечены `InMemoryOnly = true`. Их крошечные наборы событий дешевле переиграть, чем загружать и сохранять в `IProjectionStore`. Дескриптор цепочки `RenewLoanStateProjector` всегда существует только в памяти (`IChainedProjector<TState>.InMemoryOnly == true`), а цепочные загрузки обходят `IProjectionStore` и `LRUCache`; составное состояние и состояния стадий никогда не сохраняются. Более крупные проекции экземпляров, книг и участников остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 Обзор REST API

- `GET /library-loans/copies` — все физические экземпляры в каталоге (`200 OK`)
- `POST /library-loans/copies` — добавить экземпляр в каталог (`201 Created`)
- `GET /library-loans/copies/{copyId}` — физический экземпляр по штрихкоду (`200 OK`)
- `PUT /library-loans/copies/{copyId}/loan` — выдать экземпляр участнику (`200 OK`)
- `DELETE /library-loans/copies/{copyId}/loan` — вернуть выданный экземпляр (`204 No Content`)
- `PATCH /library-loans/copies/{copyId}/loan` — продлить активную выдачу, используя только идентификатор экземпляра и `{ "days": N }`; возвращает `LoanResponse(copyId, memberId, dueDate)` (`200 OK`)
- `GET /library-loans/books` — все зарегистрированные книги и активные резервации (`200 OK`)
- `GET /library-loans/books/{bookId}` — детали книги и активные резервации (`200 OK`)
- `PUT /library-loans/books/{bookId}/reservations/{memberId}` — зарезервировать книгу (`201 Created`)
- `DELETE /library-loans/books/{bookId}/reservations/{memberId}` — отменить резервацию книги (`200 OK`)
- `GET /library-loans/members` — все участники библиотеки (`200 OK`)
- `GET /library-loans/members/{memberId}` — данные участника и активные выдачи (`200 OK`)
- `PUT /library-loans/members/{memberId}/suspension` — изменить статус блокировки участника (`200 OK`)

---

## 💡 Вывод

**Подход Filin (DCB)** решает классический компромисс между согласованностью и конкурентностью в event-sourced архитектурах:

1. **Высокая конкурентность**: независимые экземпляры, книги и участники выполняются полностью параллельно без конкуренции за блокировки.
2. **Цепочка чтений**: команды могут динамически определять идентификаторы сущностей (`BorrowerId`, `BookId`) по состоянию более ранних стадий, сохраняя единую атомарную границу согласованности по объединению накопленных запросов и checkpoint первого чтения.
3. **Строгие гарантии инвариантов**: ограничения между сущностями (лимит 3 экземпляра на участника, лимит 2 продления, проверка блокировки и резерваций) строго согласованы внутри динамической границы.
4. **Чистая доменная логика**: deciders, проекторы стадий и дескрипторы цепочек остаются декларативными, без побочных эффектов и легко тестируются.
5. **Декларативные границы**: границы и стадии цепочек конфигурируются атрибутами (`[EventTag]`, `[QueryTagParameters]`, `[ChainedProjector]`, `[ChainStage]`, `[ChainStageTag]`), исключая шаблонный код блокировок хранилища.
