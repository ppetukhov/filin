# Prevent Record Duplication

[English](PreventRecordDuplication.md) | [Русский](../../ru/examples/PreventRecordDuplication.md)

Based on [dcb.events/examples/prevent-record-duplication](https://dcb.events/examples/prevent-record-duplication/). Sample: [`samples/PreventRecordDuplication`](../../../samples/PreventRecordDuplication/README.md).

## Challenge

Process an operation only once even when the client retries the request. The client supplies an idempotency token together with a server-side order id. The core problem is rejecting duplicate retries atomically with order placement without coupling domain identifiers to the client or adding an external token store.

## Traditional approaches

- **Client-generated identifier:** let the client choose the entity id (for example a UUID) and reject a second order with the same id; this gives clients control over domain identity and can expose or encourage probing of identifiers.
- **Pre-issued server token:** issue and store a temporary token in a database or cache before use and invalidate it on submission; this requires extra infrastructure, TTL cleanup, and locks against concurrent submissions.

## DCB model

Event: `OrderPlaced(orderId, idempotencyToken)`.

Command: `PlaceOrder(orderId, idempotencyToken)`.

Projection: `IdempotencyTokenWasUsed(token)`, false initially and set to true by `OrderPlaced`.

The command reads only the token boundary and rejects a token that was already used.

## Filin implementation

`PlaceOrder` declares only the `idempotencyToken` tag with `[EventTag]`, because that is the read boundary. `OrderPlaced` declares both `orderId` and `idempotencyToken` attributes, so the stored event carries both tags. To avoid colliding with `ProductReviews.OrderPlaced` in the repository build, the Filin event type name is `pOrderPlaced`; in DCB notation it is the `OrderPlaced` event.

`OrderPlacementStateProjector` collects used tokens; `PlaceOrderDecider` rejects duplicates with `ORDER_ALREADY_PLACED`.

## Scenarios

The tests cover placing an order with a previously used token and with a new token.

Run:

```bash
dotnet test samples/PreventRecordDuplication/PreventRecordDuplication.slnx -c Release
```
