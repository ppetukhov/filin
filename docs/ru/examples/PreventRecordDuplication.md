# Prevent Record Duplication

[English](../../en/examples/PreventRecordDuplication.md) | [Русский](PreventRecordDuplication.md)

По мотивам [dcb.events/examples/prevent-record-duplication](https://dcb.events/examples/prevent-record-duplication/). Пример: [`samples/PreventRecordDuplication`](../../../samples/PreventRecordDuplication/README.md).

## Задача

Обработать операцию только один раз, даже если клиент повторяет запрос. Клиент передаёт idempotency token вместе с серверным идентификатором заказа. Основная проблема — атомарно отклонить повтор при размещении заказа, не передавая идентификатор сущности клиенту и не добавляя внешнее хранилище токенов.

## Традиционные подходы

- **Идентификатор от клиента:** позволить клиенту выбирать id сущности (например UUID) и отклонять повторный заказ с тем же id; это передаёт клиенту контроль над доменной идентичностью и позволяет подбирать или исследовать идентификаторы.
- **Заранее выданный серверный токен:** выдать и сохранить временный токен в базе или кэше до использования и инвалидировать его при отправке; это требует дополнительной инфраструктуры, очистки по TTL и блокировок при одновременных отправках.

## Модель DCB

Событие: `OrderPlaced(orderId, idempotencyToken)`.

Команда: `PlaceOrder(orderId, idempotencyToken)`.

Проекция: `IdempotencyTokenWasUsed(token)` — изначально false, после `OrderPlaced` становится true.

Команда читает только границу токена и отклоняет уже использованный токен.

## Реализация на Filin

`PlaceOrder` объявляет только тег `idempotencyToken` атрибутом `[EventTag]`, потому что это граница чтения. `OrderPlaced` объявляет оба атрибута `orderId` и `idempotencyToken`, поэтому сохранённое событие несёт оба тега. Чтобы не конфликтовать с `ProductReviews.OrderPlaced` в сборке репозитория, тип события Filin называется `pOrderPlaced`; в нотации DCB это событие `OrderPlaced`.

`OrderPlacementStateProjector` собирает использованные токены; `PlaceOrderDecider` отклоняет дубликаты ошибкой `ORDER_ALREADY_PLACED`.

## Сценарии

Тесты покрывают заказ с уже использованным токеном и с новым токеном.

Запуск:

```bash
dotnet test samples/PreventRecordDuplication/PreventRecordDuplication.slnx -c Release
```
