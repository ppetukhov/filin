# Отзывы о товарах — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/ProductReviews.md) | [Русский](ProductReviews.md)

Реализация примера **Product Reviews** по спецификации [dcb.events/examples/product-reviews/](https://dcb.events/examples/product-reviews/) на **Filin** и **DCB**. Исходный код — в `playground/ProductReviews`.

---

## 🎯 Задача

Правила отзывов одновременно связывают `Product`, `Customer` и `Order`:

1. **Один отзыв на пару**: покупатель может оставить не более одного отзыва на товар.
2. **Только подтверждённая покупка**: отзыв разрешён только покупателю, оформившему заказ с этим товаром.
3. **Снятые с продажи товары**: для них новые отзывы запрещены.

### Основная проблема:

Как при `ReviewProduct` проверить события `OrderPlaced` (покупатель + товар), существующие `ProductReviewed` и `ProductDelisted`, не создавая искусственный «relation aggregate» и не используя eventual consistency с компенсациями?

---

## 🏛 Традиционные подходы

### 1. Монолитный `ProductAggregate`

Отзывы хранятся в потоке товара; все покупатели популярного товара конкурируют за один поток, а заказы находятся в других потоках.

### 2. Агрегат на пару (Product, Customer)

Поток `review-p1-c1` изолирует отзывы пары, но история заказов и статус товара остаются в других потоках, поэтому проверка покупки и снятия с продажи требует read model без строгой согласованности.

### 3. Саги и компенсации

Команда выполняется сразу, затем нарушение правил исправляется асинхронно. Сложно, дорого и плохо для пользователя.

---

## ⚡ Подход Filin

### 1. Динамические мультитеговые границы

События объявляют теги сущностей:

- `ProductReviewed` — `product:{productId}` **и** `customer:{customerId}`.
- `OrderPlaced` — `customer:{customerId}` и `product:{productId}` для каждой позиции.
- `ProductDelisted` — `product:{productId}`.

При `ReviewProduct` граница объединяет запросы:
1. `OrderPlaced` по `product:{productId}` и `customer:{customerId}`
2. `ProductReviewed` по `product:{productId}` и `customer:{customerId}`
3. `ProductDelisted` по `product:{productId}`

Отзывы других покупателей того же товара и отзывы того же покупателя на другие товары выполняются параллельно.

### 2. Состояние решения и decider

```csharp
public sealed record ProductReviewState
{
    public bool IsBoughtByCustomer { get; init; }
    public bool IsReviewedByCustomer { get; init; }
    public bool IsDelisted { get; init; }
}
```

```csharp
public static DecideResult Decide(ReviewProduct command, ProductReviewState state)
{
    if (command.Rating is < 1 or > 5)
        return DomainErrors.Review.InvalidRating(command.Rating);

    if (state.IsDelisted)
        return DomainErrors.Product.Delisted(command.ProductId);

    if (!state.IsBoughtByCustomer)
        return DomainErrors.Review.NotVerifiedPurchase(command.CustomerId, command.ProductId);

    if (state.IsReviewedByCustomer)
        return DomainErrors.Review.AlreadyReviewed(command.CustomerId, command.ProductId);

    return new V1.ProductReviewed(
            command.ProductId, command.CustomerId, command.Rating, command.Comment)
        .ToDcbEvent(command);
}
```

### 3. Мультитеговая запись события заказа

```csharp
[EventType("OrderPlaced")]
public sealed record OrderPlaced(CustomerId CustomerId, ImmutableArray<OrderLine> Lines)
{
    public Tags GetTags()
    {
        var tags = new Tag[Lines.Length + 1];
        var i = 0;
        tags[i++] = $"customer:{CustomerId}";
        foreach (var line in Lines)
        {
            tags[i++] = $"product:{line.ProductId}";
        }
        return new Tags(tags);
    }
}
```

### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

### 5. Фабрика DomainErrors

Ошибки возвращаются через `DecideResult`/`DomainErrors` и отображаются в HTTP `422` Problem Details.

### 6. In-memory проекторы

`PlaceOrderStateProjector`, `ProductDelistStateProjector`, `ProductReviewStateProjector` и `ReviewViewProjector` помечены `InMemoryOnly = true`: они хранят небольшие boolean/flag-состояния или одно событие отзыва на пару товар-клиент. Переиграть эти события дешевле, чем сохранять проекции; агрегированные списки товаров и отзывов остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /product-reviews/products` — все товары (`200 OK`)
- `POST /product-reviews/orders` — оформить заказ (`201 Created`)
- `POST /product-reviews/products/{productId}/reviews` — оставить отзыв (`201 Created`)
- `DELETE /product-reviews/products/{productId}` — снять товар с продажи (`204 No Content`)
- `GET /product-reviews/products/{productId}/reviews` — отзывы товара (`200 OK`)
- `GET /product-reviews/products/{productId}/reviews/{customerId}` — отзыв покупателя (`200 OK`)

---

## 💡 Вывод

1. **Связи без агрегатов**: теги разных типов образуют запрос ровно по границе ограничения.
2. **Параллелизм**: отзывы разных товаров и покупателей выполняются параллельно.
3. **Строгие инварианты**: покупка, один отзыв на пару и снятие с продажи согласованы в границе.
4. **Универсальный паттерн**: подходит для голосований, назначений, подписок и любых правил «один раз на A и B».
