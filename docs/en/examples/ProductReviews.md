# Product Reviews

[English](ProductReviews.md) | [Русский](../../ru/examples/ProductReviews.md)

Based on [dcb.events/examples/product-reviews](https://dcb.events/examples/product-reviews/). Sample: [`samples/ProductReviews`](../../../samples/ProductReviews/README.md).

## Challenge

- A customer can review a product only once.
- Only customers who bought the product can review it.
- A delisted product can no longer be reviewed.

The core problem is checking purchase, prior review, and delisting atomically when orders, reviews, and product state live in separate streams.

## Traditional approaches

- **`Product` aggregate:** keep reviews in the product stream and check for a prior review there; every customer reviewing a popular product competes for one stream, and the product aggregate must learn about orders from separate streams.
- **`Review` aggregate per `(product, customer)`:** isolate each review stream; this enforces one review per customer, but purchase history and delisting live elsewhere and require out-of-band read-model checks.
- **Eventual consistency:** accept reviews and validate purchase or delisting asynchronously, compensating by hiding or deleting invalid reviews; this adds sagas, race conditions, and poor user experience when a published review is removed.

## DCB model

Events: `OrderPlaced(customer, lines)`, `ProductReviewed(product, customer, rating)`, `ProductDelisted(product)`.

Commands: `PlaceOrder`, `ReviewProduct`, `DelistProduct`.

Projections: `ProductBoughtByCustomer`, `ProductReviewedByCustomer`, `ProductListed`. `ProductListed` starts as true and becomes false on `ProductDelisted`.

An order is tagged with the customer and with every product in its lines. A review query combines `product` and `customer`, so it matches only the order/review relation for that pair; delisting is read by `product` alone.

## Filin implementation

`OrderPlaced` and `PlaceOrder` build a tag per order line because the number of products is dynamic; fixed tags on `ProductReviewed` and `ProductDelisted` use `[EventTag]`. `ProductReviewStateProjector` stores purchased and reviewed `(product, customer)` pairs plus delisted product ids. `ReviewProductDecider` checks delisting, purchase, duplicate review, and rating range.

## Scenarios

The tests cover duplicate reviews, reviews by another customer, reviews of another product, unverified purchases, delisting, reviewed products, placing orders, and empty orders.

Run:

```bash
dotnet test samples/ProductReviews/ProductReviews.slnx -c Release
```
