# Динамическая цена товара — Dynamic Consistency Boundaries (DCB) с Filin

[English](../../en/examples/DynamicProductPrice.md) | [Русский](DynamicProductPrice.md)

Реализация примера **Dynamic Product Price** по спецификации [dcb.events/examples/dynamic-product-price/](https://dcb.events/examples/dynamic-product-price/) на **Filin** и **DCB**. Исходный код — в `playground/DynamicProductPrice`.

---

## 🎯 Задача

Цены товаров часто меняются, а при оформлении заказа нужно проверить согласованность цены:

1. **Цена, показанная клиенту**: заказ оформляется по цене, которую увидел покупатель.
2. **Проверка актуальности**: если показанная цена уже недействительна, заказ отклоняется.
3. **Частые изменения цен**: цену можно менять в любой момент, не блокируя корзины.
4. **Льготный период**: после изменения старая цена остаётся действительной **10 минут**, чтобы успеть оформить заказ.
5. **Корзина с несколькими товарами**: все позиции проверяются атомарно; ошибка по одному товару отклоняет весь заказ.

### Основная проблема:

Как проверять динамические цены и льготный период по одному или нескольким товарам, не складывая товары, цены и заказы в один поток, не усложняя read model и не допуская гонок?

---

## 🏛 Традиционные подходы

### 1. Монолитный aggregate / один поток

Товары, изменения цен и заказы в одном `ProductAggregate`/`CatalogAggregate`. Большой поток заказов создаёт конкуренцию за блокировку и конфликты оптимистической блокировки.

### 2. Eventual consistency и read model

Обработчик команды проверяет цену по read model, вынуждая его хранить полную историю цен и вносить задержку eventual consistency.

### 3. Отдельные сервисы проверки

Внешняя таблица или микросервис дублируют доменную логику и усложняют эксплуатацию.

---

## ⚡ Подход Filin

### 1. Динамические границы по тегам нескольких товаров

`OrderProducts` строит теги для каждого товара в корзине:

```csharp
public sealed record OrderProducts(
    OrderId OrderId,
    ImmutableArray<CartItemInput> Items,
    DateTimeOffset OrderedAt) : ICommand<ProductPriceState>
{
    public Tags GetTags()
    {
        var tagList = new List<Tag> { $"order:{OrderId.Value}" };
        foreach (var item in Items)
        {
            tagList.Add($"product:{item.ProductId.Value}");
        }
        return [.. tagList];
    }
}
```

Граница охватывает все теги `product:{...}` корзины атомарно.

### 2. Состояние решения и льготный период

```csharp
public sealed record ProductPriceState
{
    public ImmutableDictionary<ProductId, ImmutableList<PriceEntry>> Products { get; init; } =
        ImmutableDictionary<ProductId, ImmutableList<PriceEntry>>.Empty;

    public bool IsPriceValid(ProductId productId, decimal submittedPrice, DateTimeOffset now, TimeSpan? gracePeriod = null)
    {
        if (!Products.TryGetValue(productId, out var history) || history.IsEmpty)
            return false;

        var effectiveGracePeriod = gracePeriod ?? TimeSpan.FromMinutes(10);

        if (submittedPrice == history.Price)
            return true;

        for (var i = 1; i < history.Count; i++)
        {
            var entry = history[i];
            var supersededAt = history[i - 1].EffectiveFrom;

            if (entry.Price == submittedPrice && (now - supersededAt) <= effectiveGracePeriod)
                return true;
        }

        return false;
    }
}
```

### 3. Атомарная проверка всей корзины

```csharp
public static DecideResult Decide(OrderProducts command, ProductPriceState state)
{
    var orderedItemsBuilder = ImmutableArray.CreateBuilder<OrderedItem>();

    foreach (var item in command.Items)
    {
        if (item.Quantity <= 0)
            return DomainErrors.Product.InvalidQuantity(item.ProductId);

        if (!state.IsPriceValid(item.ProductId, item.DisplayedPrice, command.OrderedAt, TimeSpan.FromMinutes(10)))
            return DomainErrors.Product.PriceNoLongerValid(item.ProductId, item.DisplayedPrice);

        orderedItemsBuilder.Add(new OrderedItem(item.ProductId, item.DisplayedPrice, item.Quantity));
    }

    return new V1.ProductsOrdered(command.OrderId, orderedItemsBuilder.ToImmutable(), command.OrderedAt).ToDcbEvent(command);
}
```

### 4. FailFast-проекторы

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

### 5. Фабрика DomainErrors

Ошибки возвращаются через `DecideResult`/`DomainErrors` (например, `PRICE_NO_LONGER_VALID`, `INVALID_PRODUCT_PRICE`) и отображаются в HTTP `422` Problem Details.

### 6. In-memory проекторы

`OrderViewProjector` помечен `InMemoryOnly = true`, потому что заказ строится из одного небольшого события `ProductsOrdered`; переиграть его дешевле, чем загружать и сохранять проекцию в `IProjectionStore`. Более крупные проекции (товары, история цен и списки заказов) остаются персистентными, а `Playground.Web` по-прежнему подключает `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API

- `GET /dynamic-product-price/products` — список товаров (`200 OK`)
- `POST /dynamic-product-price/products` — добавить товар с начальной ценой (`201 Created`)
- `GET /dynamic-product-price/products/{productId}` — товар и история цен (`200 OK`)
- `PUT /dynamic-product-price/products/{productId}/price` — изменить цену и запустить 10-минутный льготный период (`204 No Content`)
- `GET /dynamic-product-price/orders` — список заказов (`200 OK`)
- `POST /dynamic-product-price/orders` — оформить заказ с проверкой цены (`201 Created`)
- `GET /dynamic-product-price/orders/{orderId}` — детали заказа (`200 OK`)

---

## 💡 Вывод

1. **Параллелизм**: изменения цен и заказы по разным товарам не блокируют друг друга.
2. **Гибкий льготный период**: временные правила проверяются детерминированно в лёгком состоянии.
3. **Мультитоварные корзины**: все позиции проверяются атомарно по принципу «всё или ничего».
4. **Чистая логика**: deciders и projectors чистые и тестируемые.
5. **Декларативные границы**: теги `product:{productId}` заменяют ручные блокировки.
