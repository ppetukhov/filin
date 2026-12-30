# Product Reviews

[English](../../en/examples/ProductReviews.md) | [Русский](ProductReviews.md)

По мотивам [dcb.events/examples/product-reviews](https://dcb.events/examples/product-reviews/). Пример: [`samples/ProductReviews`](../../../samples/ProductReviews/README.md).

## Задача

- Клиент может оставить только один отзыв на товар.
- Оставлять отзыв могут только клиенты, купившие товар.
- Снятый с продажи товар нельзя больше оценивать.

## Модель DCB

События: `OrderPlaced(customer, lines)`, `ProductReviewed(product, customer, rating)`, `ProductDelisted(product)`.

Команды: `PlaceOrder`, `ReviewProduct`, `DelistProduct`.

Проекции: `ProductBoughtByCustomer`, `ProductReviewedByCustomer`, `ProductListed`. `ProductListed` изначально true и становится false на `ProductDelisted`.

Заказ помечается тегом клиента и тегом каждого товара из строк. Запрос отзыва объединяет `product` и `customer`, поэтому видит только связь заказ/отзыв для этой пары; снятие с продажи читается только по `product`.

## Реализация на Filin

`OrderPlaced` и `PlaceOrder` строят тег для каждой строки заказа, потому что число товаров динамическое; фиксированные теги `ProductReviewed` и `ProductDelisted` объявлены атрибутами `[EventTag]`. `ProductReviewStateProjector` хранит купленные и оценённые пары `(product, customer)` и множество снятых товаров. `ReviewProductDecider` проверяет снятие с продажи, покупку, повторный отзыв и диапазон оценки.

## Сценарии

Тесты покрывают повторный отзыв, отзыв другого клиента, отзыв на другой товар, отзыв без покупки, снятие с продажи, уже оценённый товар, размещение заказа и пустой заказ.

Запуск:

```bash
dotnet test samples/ProductReviews/ProductReviews.slnx -c Release
```
