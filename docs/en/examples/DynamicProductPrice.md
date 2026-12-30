# Dynamic Product Price

[English](DynamicProductPrice.md) | [Русский](../../ru/examples/DynamicProductPrice.md)

Based on [dcb.events/examples/dynamic-product-price](https://dcb.events/examples/dynamic-product-price/). Sample: [`samples/DynamicProductPrice`](../../../samples/DynamicProductPrice/README.md).

## Challenge

- Orders must use the price displayed to the customer while that price is valid.
- Product prices can change at any time.
- A replaced price remains valid for a ten-minute grace period.
- A multi-product cart is accepted or rejected atomically.

The core problem is validating an order against the displayed price and its grace period across independent product and order streams without racing concurrent price changes.

## Traditional approaches

- **Aggregate pattern:** keep product prices and orders in one `Product` or `Catalog` aggregate; strong consistency comes at the cost of serializing all checkouts and price changes for a product, causing contention.
- **Eventual consistency / read-model price validation:** check a projected price model before accepting an order; the read model must track temporal price history for the grace period, and projection lag can accept an outdated price or reject a valid one.

## DCB model

Events: `ProductDefined`, `ProductPriceChanged`, `ProductOrdered`, `ProductsOrdered`.

Commands: `DefineProduct`, `ChangeProductPrice`, `OrderProduct`, `OrderProducts`.

Projections:

- `ProductPrice(product)`: current price;
- `ProductReplacedPrice(product, priceChange)`: replaced price and `validUntil`.

`ChangeProductPrice` records the old price and `now + 10 minutes`. `OrderProduct` accepts the current price or a replaced price whose `validUntil` is still in the future. `OrderProducts` checks every cart item in one command and tags the order with every product id.

## Filin implementation

`ProductPriceChanged` carries the fixed `product` and `priceChange` tags via `[EventTag]` attributes. `ProductPriceStateProjector` maintains the current price map and replaced-price history. `OrderProducts` and `ProductsOrdered` need a tag per cart item; those dynamic collection tags are built explicitly because attributes only annotate fixed parameters.

## Scenarios

The tests cover defining products, changing prices, single-product ordering with valid/invalid/expired prices, ordering during the grace period, repeated price changes, empty carts, and multi-product carts.

Run:

```bash
dotnet test samples/DynamicProductPrice/DynamicProductPrice.slnx -c Release
```
