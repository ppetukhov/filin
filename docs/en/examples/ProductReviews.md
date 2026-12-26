# Product Reviews — Dynamic Consistency Boundaries (DCB) with Filin

[English](ProductReviews.md) | [Русский](../../ru/examples/ProductReviews.md)

This repository contains a complete, production-ready implementation of the **Product Reviews** example based on the specification from [dcb.events/examples/product-reviews/](https://dcb.events/examples/product-reviews/), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In a product review system, business domain rules often span relations between multiple domain concepts simultaneously:

1. **One Review Per Customer & Product**: A customer can review a specific product at most once.
2. **Verified Purchases Only**: Only customers who have actually purchased the product (recorded via an order) are authorized to review it.
3. **Delisted Products**: Products that have been delisted can no longer accept new reviews.

### The Core Problem in Event Sourcing & DDD:

Many business constraints are not about a single entity, but about the *relation* between two or more entities (Customer, Product, Order). In traditional Event Sourcing:
- How do you verify `OrderPlaced` events (Customer + Product) AND existing `ProductReviewed` events AND `ProductDelisted` events during a `ReviewProduct` command?
- How do you avoid creating artificial "Relation Aggregates" or bloated aggregate roots that cause severe database lock contention?
- How do you enforce strong consistency for relationship rules without relying on eventually consistent background sagas and complex compensation logic?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle multi-entity relation invariants through one of three trade-offs:

### 1. Monolithic Product Aggregate Root

- **Mechanism**: Store reviews directly inside the `Product` aggregate stream and check for prior reviews by the customer within that stream.
- **Drawback**: Every customer reviewing a popular product competes for write access to the same event stream, leading to high optimistic concurrency failures. Furthermore, the `Product` aggregate must somehow stay informed about customer orders happening in separate order streams.

### 2. Review Aggregate per (Product, Customer) Pair

- **Mechanism**: Create a dedicated aggregate per product and customer combination with a stream identifier like `review-p1-c1`.
- **Drawback**: While this isolates individual review streams and enforces the "one review per customer" rule, order history (`OrderPlaced`) and product status (`ProductDelisted`) reside in separate streams. Consequently, checking purchase verification and product delisting status requires querying out-of-band Read Models, losing strong consistency guarantees.

### 3. Eventual Consistency with Compensation (Sagas / Process Managers)

- **Mechanism**: Allow commands to execute asynchronously against individual aggregates, then validate rules via Read Models after the fact. If a customer reviews an unbought or delisted product, issue a compensating event to delete or hide the review.
- **Drawback**: High operational overhead, race conditions under concurrent requests, and poor user experience (a user receives a "review published" confirmation only to have it revoked later).

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed, static aggregate boundaries, consistency boundaries are dynamically constructed at runtime based on event tags declared on commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Multi-Tag Consistency Boundaries

Events declare domain tags representing the entities they affect:
- `ProductReviewed` is tagged with `product:{productId}` **AND** `customer:{customerId}`.
- `OrderPlaced` is tagged with `customer:{customerId}` and, using multi-tagging (`tag each`), with every `product:{productId}` included in the order lines.
- `ProductDelisted` is tagged with `product:{productId}`.

When `ReviewProduct` is executed, Filin dynamically forms a consistency boundary combining query items for:
1. `OrderPlaced` matching `product:{productId}` AND `customer:{customerId}`
2. `ProductReviewed` matching `product:{productId}` AND `customer:{customerId}`
3. `ProductDelisted` matching `product:{productId}`

This guarantees strong consistency across all three invariants during command evaluation, while reviews of other products by the same customer or reviews of the same product by other customers execute completely in parallel!

#### 2. Specialized Decision States & Deciders

Instead of loading full aggregate state into memory, `ProductReviewStateProjector` projects only the events matching the dynamic tags into a lightweight decision state (`ProductReviewState`):

```csharp
public sealed record ProductReviewState
{
    public bool IsBoughtByCustomer { get; init; }
    public bool IsReviewedByCustomer { get; init; }
    public bool IsDelisted { get; init; }
}
```

The decider validates all invariants deterministically:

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

#### 3. Multi-Tagged Event Emission on Orders

When an order is placed, `OrderPlaced` dynamically tags all products in the order alongside the customer:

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

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unexpected event types:

```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses.

#### 6. In-Memory Projections

`PlaceOrderStateProjector`, `ProductDelistStateProjector`, `ProductReviewStateProjector`, and `ReviewViewProjector` are marked `InMemoryOnly = true`: they hold small boolean/flag states or a single review event per product/customer pair. Replaying those events is cheaper than persisting the projections; the aggregate product and review list views stay persistent, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /product-reviews/products` — Get all products (`200 OK`)
- `POST /product-reviews/orders` — Place an order (`201 Created`)
- `POST /product-reviews/products/{productId}/reviews` — Create a product review (`201 Created`)
- `DELETE /product-reviews/products/{productId}` — Delist a product (`204 No Content`)
- `GET /product-reviews/products/{productId}/reviews` — Get all reviews for a product (`200 OK`)
- `GET /product-reviews/products/{productId}/reviews/{customerId}` — Get a single review by customer (`200 OK`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** demonstrates how constraints on relations between entities can be enforced strongly without modeling the relation as an aggregate or lookup table of its own:

1. **Relation Constraints Without Aggregates**: Tags of different types combine into a Query that is as narrow as the constraint.
2. **High Concurrency**: Reviews for different products or by different customers execute completely in parallel without stream locks.
3. **Strong Invariants**: Verified purchase checks, single-review rules, and product delisting checks are strongly consistent within the dynamic boundary.
4. **Universal Pattern**: The same pattern applies to votes per poll, project assignments, course subscriptions, or any "once per A and B" rule.
