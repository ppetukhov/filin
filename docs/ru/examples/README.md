# Примеры DCB

[English](../../en/examples/README.md) | [Русский](README.md)

Девять доменных примеров по [dcb.events/examples](https://dcb.events/examples/), реализованных на Filin. Каждый пример — самостоятельное решение в [`samples/`](../../../samples/README.md), которое также собирается в составе решения репозитория.

Примеры содержат только домен: события, команды, состояния решений, проекторы, decider-ы и сценарные тесты. Им не нужны HTTP, PostgreSQL или Docker. [`QuickStart`](../../../samples/QuickStart/README.md) остаётся сквозным примером с Minimal API и PostgreSQL.

| Пример | Задача | Динамические теги |
| --- | --- | --- |
| [Bike Rental](BikeRental.md) | Жизненный цикл велосипедов, лимиты аренды, возврат с повреждением | `bike`, `member` |
| [Course Subscriptions](CourseSubscriptions.md) | Вместимость курса и лимит подписок студента | `course`, `student` |
| [Dynamic Product Price](DynamicProductPrice.md) | Проверка показанной цены и grace period | `product`, `priceChange` |
| [Invoice Number](InvoiceNumber.md) | Непрерывная последовательность номеров счетов | `invoiceNumber` |
| [Library Loans](LibraryLoans.md) | Выдачи, продления, блокировки, брони, chained reads | `copy` → `member`, `book` |
| [Opt-In Token](OptInToken.md) | Одноразовый OTP с истечением срока | `emailAddress`, `otp` |
| [Prevent Record Duplication](PreventRecordDuplication.md) | Идемпотентное размещение заказа | `idempotencyToken`, `orderId` |
| [Product Reviews](ProductReviews.md) | Подтверждённые отзывы: один отзыв на пару клиент-товар | `product`, `customer` |
| [Unique Username](UniqueUsername.md) | Глобальная уникальность username и период удержания | `username` |

Запуск примера через его решение:

```bash
dotnet test samples/BikeRental/BikeRental.slnx -c Release
```

Все примеры устроены одинаково:

- команды и события объявляют теги атрибутами `[EventTag]`;
- проекторы строят только то состояние решения, которое нужно команде;
- decider-ы проверяют инварианты и возвращают события или доменную ошибку;
- сценарные тесты воспроизводят сценарии dcb.events без инфраструктуры.
