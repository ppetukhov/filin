# Dynamic Product Price — Dynamic Consistency Boundaries (DCB) with Filin

[English](DynamicProductPrice.md) | [Русский](../../ru/examples/DynamicProductPrice.md)

This repository contains a complete, production-ready implementation of the **Dynamic Product Price** example based on the specification from [dcb.events/examples/dynamic-product-price/](https://dcb.events/examples/dynamic-product-price/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In a dynamic e-commerce system, product prices change frequently due to promotions, currency fluctuations, or market adjustments. Validating price correctness during checkout introduces complex consistency requirements:

1. **Displayed Price Verification**: Orders must process using the price displayed to the customer at checkout.
2. **Dynamic Price Validation**: If a displayed price is no longer valid, order creation must be rejected.
3. **Frequent Price Adjustments**: Product prices can be updated at any time without locking customer shopping carts.
4. **Configurable Grace Period**: When a price changes, previous prices remain valid for checkout during a configurable **10-minute grace period** to accommodate users who added items to their cart right before a price change.
5. **Multi-Item Shopping Carts**: Customers can purchase multiple products simultaneously in a single order, requiring atomic validation of dynamic prices across all items in the cart.

### The Core Problem in Event Sourcing & DDD:

How do you enforce dynamic price validation and grace periods across single or multiple products during checkout without:
- Storing product definition, price change, and customer order events in a single massive event stream or monolithic aggregate root?
- Overcomplicating Read Models by forcing them to maintain complex, temporal historical state solely for command validation?
- Introducing race conditions where price changes cause valid checkout attempts to fail or allow purchases at outdated/unapproved prices?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle dynamic price validation through one of three trade-offs:

### 1. Monolithic Aggregate Pattern (Single Event Stream)

- **Mechanism**: Store product definitions, price adjustments, and customer orders within a single `ProductAggregate` or `CatalogAggregate` event stream.
- **Drawback**: Only works if all price changes and order placements for a product share the same stream. High-volume order activity creates severe concurrency contention on the product stream, causing optimistic concurrency exceptions and bottlenecking checkout throughput.

### 2. Eventual Consistency with Read Model Queries

- **Mechanism**: The command handler queries a Read Model to verify whether the displayed price is currently active before accepting the order.
- **Drawback**: Forces the Read Model to maintain detailed temporal price history for grace period evaluation, introducing unnecessary complexity into read-side projections. Furthermore, eventual consistency lag can cause race conditions during price updates.

### 3. Separate Dedicated Verification Models / Out-of-Band Validation Services

- **Mechanism**: Maintain a dedicated microservice or relational database table to log price changes and handle pre-checkout price verification.
- **Drawback**: Increases operational overhead, duplicates domain logic outside the event-sourced core, and breaks aggregate boundary isolation guarantees.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed, static aggregate roots, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Multi-Product Tag-Based Boundaries

Commands declare affected domain tags. For shopping carts containing multiple items, `OrderProducts` dynamically constructs tags for each product in the cart:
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
When `OrderProducts` is executed, Filin dynamically forms a single atomic consistency boundary covering all product tags involved in the cart (`product:{productId1}`, `product:{productId2}`, etc.).

#### 2. Specialized Decision States & Grace Period Evaluation

Instead of loading full aggregate or catalog state into memory, `ProductPriceStateProjector` projects price history events into a lightweight decision state (`ProductPriceState`):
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

        // 1. Current price is always valid
        if (submittedPrice == history.Price)
            return true;

        // 2. Previous prices remain valid for 10 minutes after being replaced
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

#### 3. Atomic Multi-Item Order Validation

The decider validates all items in the shopping cart deterministically. If any single product price is invalid or its grace period has expired, the entire order is atomically rejected:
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

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses (e.g. `PRICE_NO_LONGER_VALID`, `INVALID_PRODUCT_PRICE`).

#### 6. In-Memory Projections

`OrderViewProjector` is marked `InMemoryOnly = true` because each order is built from a single small `ProductsOrdered` event; replaying that event is cheaper than loading and saving the projection in `IProjectionStore`. Larger projections (products, price history, and order lists) stay persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /dynamic-product-price/products` — Retrieve all catalog products (`200 OK`)
- `POST /dynamic-product-price/products` — Register a new product with an initial price (`201 Created`)
- `GET /dynamic-product-price/products/{productId}` — Retrieve details and price history for a specific product (`200 OK`)
- `PUT /dynamic-product-price/products/{productId}/price` — Update product price and initiate 10-minute grace period (`204 NoContent`)
- `GET /dynamic-product-price/orders` — Retrieve all placed orders (`200 OK`)
- `POST /dynamic-product-price/orders` — Place a shopping cart order with dynamic price validation (`201 Created`)
- `GET /dynamic-product-price/orders/{orderId}` — Retrieve details for a specific order (`200 OK`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** resolves the classic trade-off between consistency and concurrency in Event-Sourced e-commerce architectures:

1. **High Concurrency**: Price changes and order placements across unrelated products execute completely in parallel without stream lock contention.
2. **Flexible Grace Period & Dynamic Price Enforcement**: Temporal price validation rules (such as 10-minute grace windows) are evaluated deterministically inside lightweight decision states.
3. **Multi-Product Shopping Cart Support**: Orders containing multiple items form a dynamic boundary spanning all cart items, ensuring atomic all-or-nothing validation.
4. **Clean Domain Logic**: Deciders and projectors remain pure, side-effect-free, and highly testable functions.
5. **Declarative Boundaries**: Consistency boundaries are formed dynamically via event tags (`product:{productId}`), eliminating complex database storage locking code.
