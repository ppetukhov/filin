# Product Reviews

[English](ProductReviews.md) | [Русский](../../ru/examples/ProductReviews.md)

Based on [dcb.events/examples/product-reviews](https://dcb.events/examples/product-reviews/). Sample: [`samples/ProductReviews`](../../../samples/ProductReviews/README.md).

## Challenge

- A customer can review a product only once.
- Only customers who bought the product can review it.
- A delisted product can no longer be reviewed.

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
