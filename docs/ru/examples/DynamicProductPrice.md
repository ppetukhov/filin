# Dynamic Product Price

[English](../../en/examples/DynamicProductPrice.md) | [Русский](DynamicProductPrice.md)

По мотивам [dcb.events/examples/dynamic-product-price](https://dcb.events/examples/dynamic-product-price/). Пример: [`samples/DynamicProductPrice`](../../../samples/DynamicProductPrice/README.md).

## Задача

- Заказ должен использовать цену, показанную клиенту, пока она действительна.
- Цены товаров могут меняться в любой момент.
- Заменённая цена остаётся действительной в течение десяти минут grace period.
- Корзина из нескольких товаров принимается или отклоняется атомарно.

Основная проблема — проверять заказ по показанной цене и её grace period в независимых потоках товаров и заказов, не проигрывая гонку с одновременным изменением цены.

## Традиционные подходы

- **Паттерн агрегата:** хранить цены товаров и заказы в одном агрегате `Product` или `Catalog`; строгая согласованность достигается ценой сериализации всех оформлений и изменений цены товара и конкуренции за поток.
- **Eventual consistency / проверка цены по read-модели:** проверять цену по проекции перед принятием заказа; read-модель должна хранить временную историю цен для grace period, а задержка проекции может принять устаревшую цену или отклонить действительную.

## Модель DCB

События: `ProductDefined`, `ProductPriceChanged`, `ProductOrdered`, `ProductsOrdered`.

Команды: `DefineProduct`, `ChangeProductPrice`, `OrderProduct`, `OrderProducts`.

Проекции:

- `ProductPrice(product)`: текущая цена;
- `ProductReplacedPrice(product, priceChange)`: заменённая цена и `validUntil`.

`ChangeProductPrice` записывает старую цену и `now + 10 minutes`. `OrderProduct` принимает текущую цену или заменённую, у которой `validUntil` ещё в будущем. `OrderProducts` проверяет все товары корзины в одной команде и помечает заказ идентификаторами всех товаров.

## Реализация на Filin

`ProductPriceChanged` объявляет фиксированные теги `product` и `priceChange` атрибутами `[EventTag]`. `ProductPriceStateProjector` хранит словарь текущих цен и историю заменённых цен. `OrderProducts` и `ProductsOrdered` требуют тег на каждый товар корзины; эти динамические теги коллекции строятся явно, потому что атрибуты аннотируют только фиксированные параметры.

## Сценарии

Тесты покрывают создание товара, изменение цены, заказ одного товара с корректной, неверной и истёкшей ценой, заказ в пределах grace period, повторное изменение цены, пустую корзину и корзину из нескольких товаров.

Запуск:

```bash
dotnet test samples/DynamicProductPrice/DynamicProductPrice.slnx -c Release
```
