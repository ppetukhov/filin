# Library Loans

[English](../../en/examples/LibraryLoans.md) | [Русский](LibraryLoans.md)

По мотивам [dcb.events/examples/library-loans](https://dcb.events/examples/library-loans/). Пример: [`samples/LibraryLoans`](../../../samples/LibraryLoans/README.md).

## Задача

- Экземпляр можно выдать только когда он доступен, а участник может держать не более трёх экземпляров.
- Выдачу можно продлить не более двух раз и только если участник не заблокирован.
- Выдачу нельзя продлить, пока книгу забронировал другой участник.
- Продление сканирует только экземпляр; участник и книга определяются из состояния экземпляра.

Основная проблема — продлевать выдачу по состоянию экземпляра, участника и книги из разных областей без устаревших проверок read-модели и глобальной блокировки.

## Традиционные подходы

- **Агрегат `Copy`:** экземпляр обслуживает выдачу и продление, а блокировку участника и брони книги он проверяет по read-модели; задержка проекции позволяет продлить выдачу заблокированному участнику или при активной брони.
- **Более крупный агрегат `Book`:** объединить экземпляры, брони и выдачи книги; популярная книга сериализует все команды, а блокировка участника затрагивает несколько книг.
- **Eventual consistency:** разрешить продление и компенсировать нарушение позже; это добавляет саги и ухудшает UX, когда физическое продление приходится отменять.

## Модель DCB

События: `CopyAddedToCatalog`, `CopyLent`, `CopyReturned`, `LoanRenewed`, `MemberSuspended`, `MemberReinstated`, `BookReserved`, `ReservationCancelled`.

Команды: `AddCopyToCatalog`, `LendCopy`, `ReturnCopy`, `RenewLoan`, `SuspendMember`, `ReinstateMember`, `ReserveBook`, `CancelReservation`.

Проекции: `CopyInCatalog`, `CopyBorrowerId`, `MemberLoanCount`, `CopyRenewals`, `MemberIsSuspended`, `CopyBookId`, `BookReservations`.

`RenewLoan(copyId)` читает состояние экземпляра по `copy`, выводит из него теги участника и книги, затем читает блокировку участника и брони книги. Три чтения образуют одну цепочную границу согласованности.

## Реализация на Filin

- Стадия 1: `CopyLoanStateProjector` (`CopyLoanState`) читает события экземпляра по `copy`.
- Стадия 2: `MemberStatusStateProjector` читает блокировку участника по выведенному `member`.
- Стадия 3: `BookReservationsStateProjector` читает брони по выведенному `book`.
- `RenewLoanStateProjector` объединяет стадии через `[ChainStage]` и `[ChainStageTag(FromStage = 1, FromState = ...)]`.

Фиксированные теги объявлены атрибутами `[EventTag]`; события бронирования несут теги `book` и `member`.

## Сценарии

Тесты покрывают выдачу и возврат экземпляров, лимит в три экземпляра, лимит продлений, заблокированного участника, брони, повторную выдачу и все сценарии цепочного продления. См. [Цепочки чтений](../chained-reads.md).

Запуск:

```bash
dotnet test samples/LibraryLoans/LibraryLoans.slnx -c Release
```
