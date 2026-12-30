# Invoice Number

[English](../../en/examples/InvoiceNumber.md) | [Русский](InvoiceNumber.md)

По мотивам [dcb.events/examples/invoice-number](https://dcb.events/examples/invoice-number/). Пример: [`samples/InvoiceNumber`](../../../samples/InvoiceNumber/README.md).

## Задача

Создавать счета с уникальными номерами, образующими непрерывную последовательность: 1, 2, 3 и так далее.

## Модель DCB

Событие: `InvoiceCreated(invoiceNumber, data)` с тегом `invoiceNumber`.

Команда: `CreateInvoice(data)`.

Проекция: нетегированная `NextInvoiceNumber`, изначально равная 1. На каждом `InvoiceCreated` она становится `invoiceNumber + 1`.

Поскольку проекция нетегированная, запрос команды совпадает со всеми событиями счетов, а условие добавления не проходит, если в это время создан любой другой счёт.

## Реализация на Filin

`NextInvoiceNumberProjector` — нетегированный проектор по `InvoiceCreated`. У `CreateInvoice` нет тегов, поэтому `CreateInvoiceDecider` берёт следующий номер из состояния проектора и использует 1, если состояния нет. Тег `invoiceNumber` события объявлен атрибутом `[EventTag]`.

## Сценарии

Тесты создают первый счёт, второй счёт после существующего и проверяют, что проектор увеличивает следующий номер.

Запуск:

```bash
dotnet test samples/InvoiceNumber/InvoiceNumber.slnx -c Release
```
