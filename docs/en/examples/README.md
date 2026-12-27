# Filin Event Sourcing & Dynamic Consistency Boundaries (DCB) Examples

[English](README.md) | [Русский](../../ru/examples/README.md)

This repository contains production-ready implementations of the **Dynamic Consistency Boundaries (DCB)** specifications from [dcb.events/examples/](https://dcb.events/examples/), built using the **Filin** Event Sourcing library for .NET.

---

## 🎯 Architecture Overview

Traditional Event Sourcing and Domain-Driven Design (DDD) often force developers to choose between two undesirable extremes:
1. **Monolithic Aggregate Roots**: Grouping multiple entities into single large event streams to enforce multi-entity rules, creating severe database lock contention and throughput bottlenecks.
2. **Eventual Consistency & Sagas**: Splitting entities into independent streams and relying on asynchronous background processors to catch rule violations, resulting in race conditions, complex compensating logic, and poor user experience.

### The Filin Solution: Dynamic Consistency Boundaries (DCB)

**Filin** eliminates static aggregate root boundaries by dynamically constructing consistency boundaries at command execution time. Commands and events declare domain tags (such as `bike:{id}`, `member:{id}`, `username:{handle}`), allowing Filin to assemble a temporary, strongly-consistent validation boundary strictly around the entities involved in the transaction.

```text
       [Command] ---> Declares Event Tags ([EventTag])
                           │
                           ▼
          [Filin Dynamic Boundary Construction]
          (Loads events matching tagged streams)
                           │
                           ▼
             [Lightweight Decision State]
                           │
                           ▼
                     [Decider.Decide]
              (Pure, deterministic validation)
                           │
                           ▼
                    [Emit DCB Events]
```

---

## 📚 Example Catalog & Documentation

Below is the complete list of implemented domain examples. Click on any example title to view its full architectural documentation, domain challenges, traditional trade-offs, and REST API specification.

### 1. 🚲 [Bike Rental](BikeRental.md)

* **Domain Challenge**: Enforce operational bike lifecycles (`Available` → `Rented` → `InRepair`), limit members to a maximum of **2 active rentals**, verify rental ownership upon return, and execute atomic damaged returns.
* **DCB Solution**: Commands dynamically declare tags for both `bike:{bikeId}` and `member:{memberId}`. `RentBikeDecider` checks availability and member rental limits inside a lightweight decision state, guaranteeing strong consistency without locking unrelated bikes or members.
* **Key Endpoints**: `POST /bike-rental/bikes`, `POST /bike-rental/bikes/{bikeId}/rent`, `POST /bike-rental/bikes/{bikeId}/return`
* **Full Documentation**: [`BikeRental.md`](BikeRental.md)

---

### 2. 🎓 [Course Subscriptions (Edu)](Edu.md)

* **Domain Challenge**: Enforce maximum student capacity per course ($N$, defaulting to 25), limit students to **10 active course subscriptions**, prevent duplicate enrollments, and guarantee global uniqueness of course names across the domain.
* **DCB Solution**: Uses dynamic tag boundaries combining `course:{courseId}` and `student:{studentId}` for subscription commands, alongside a dedicated `course_name:{name}` tag boundary for course creation and renaming.
* **Key Endpoints**: `POST /edu/courses`, `POST /edu/courses/{courseId}/students`, `POST /edu/students`
* **Full Documentation**: [`Edu.md`](Edu.md)

---

### 3. 🏷️ [Dynamic Product Price](DynamicProductPrice.md)

* **Domain Challenge**: Validate that orders process using the price displayed at checkout, support multi-item shopping carts, handle frequent price updates, and enforce a **10-minute grace period** where superseded prices remain valid for users who added items to their cart right before a price change.
* **DCB Solution**: `OrderProducts` dynamically constructs tags covering every product in the shopping cart (`product:{id1}`, `product:{id2}`...), establishing an atomic boundary where temporal price histories are evaluated inside `ProductPriceState`.
* **Key Endpoints**: `GET /dynamic-product-price/products`, `PUT /dynamic-product-price/products/{productId}/price`, `POST /dynamic-product-price/orders`
* **Full Documentation**: [`DynamicProductPrice.md`](DynamicProductPrice.md)

---

### 4. 🔢 [Invoice Number](InvoiceNumber.md)

* **Domain Challenge**: Issue unique invoice numbers that form an **unbroken, gapless sequence** (1, 2, 3...) per series to satisfy strict accounting and tax compliance rules without global database locks or missing numbers from transaction rollbacks.
* **DCB Solution**: Dynamically groups events by `series:{seriesId}` and `invoice:{invoiceId}`. Filin projects sequence state to determine the exact next number ($N + 1$) deterministically, allowing independent invoice series to issue numbers concurrently.
* **Key Endpoints**: `POST /invoicing/invoices`, `GET /invoicing/invoices/{invoiceId}`
* **Full Documentation**: [`InvoiceNumber.md`](InvoiceNumber.md)

---

### 5. 📚 [Library Loans](LibraryLoans.md)

* **Domain Challenge**: Enforce copy lending limits (max **3 active loans** per member, max **2 renewals**), verify member suspension status, check book reservations, and execute **chained lookups** when scanning a copy barcode (resolving `CopyId` → `BorrowerId` + `BookId`).
* **DCB Solution**: The `RenewLoanStateProjector` chained projector composes three independent stages: stage 1 reads copy loan state from `copy:{id}`, stage 2 derives `member:{borrowerId}` from `CopyLoanState.BorrowerId`, and stage 3 derives `book:{bookId}` from `CopyLoanState.BookId`. The command declares only the copy tag; `StateManager` loads the stages to a fixed point and `CommandHandler` appends using the union of all stage queries with the first-read checkpoint as `After`.
* **Key Endpoints**: `POST /library-loans/copies`, `PUT /library-loans/copies/{copyId}/loan`, `PATCH /library-loans/copies/{copyId}/loan`, `PUT /library-loans/books/{bookId}/reservations/{memberId}`
* **Full Documentation**: [`LibraryLoans.md`](LibraryLoans.md)

---

### 6. 🔑 [Opt-In Token](OptInToken.md)

* **Domain Challenge**: Manage double opt-in email verification and passwordless authentication using one-time verification tokens (OTP). Enforce strict **single-use confirmation** and **time-based expiration** without external Redis token caches or background cleanup jobs.
* **DCB Solution**: Constructs a narrow boundary around `emailAddress:{email}` and `otp:{otp}`. Once a confirmation event is appended, `OptInState.IsUsed` transitions to true, rejecting any subsequent verification attempts immediately.
* **Key Endpoints**: `POST /opt-in-token/sign-ups`, `POST /opt-in-token/sign-ups/confirm`
* **Full Documentation**: [`OptInToken.md`](OptInToken.md)

---

### 7. 🛡️ [Prevent Record Duplication](PreventRecordDuplication.md)

* **Domain Challenge**: Guarantee backend request **idempotency** against accidental resubmissions, network retries, and background event handler restarts without exposing internal domain UUIDs to client callers or maintaining auxiliary token databases.
* **DCB Solution**: Enforces idempotency via `idempotencyToken:{token}` tag boundaries for client commands, and deterministic sequence-derived reaction tokens (`reaction:{handler}:{sequencePosition}`) for asynchronous background event handlers.
* **Key Endpoints**: `POST /prevent-record-duplication/orders`, `GET /prevent-record-duplication/orders/{orderId}`
* **Full Documentation**: [`PreventRecordDuplication.md`](PreventRecordDuplication.md)

---

### 8. ⭐ [Product Reviews](ProductReviews.md)

* **Domain Challenge**: Enforce complex relation invariants spanning three distinct concepts: **one review per customer per product**, **verified purchase verification** (must have placed an order containing the product), and **delisted product restrictions**.
* **DCB Solution**: Dynamically combines tags across entity types (`product:{id}`, `customer:{id}`) and multi-tagged order events (`OrderPlaced`). The decider evaluates purchase history, existing reviews, and delisting state within a focused relationship boundary.
* **Key Endpoints**: `POST /product-reviews/orders`, `POST /product-reviews/products/{productId}/reviews`, `DELETE /product-reviews/products/{productId}`
* **Full Documentation**: [`ProductReviews.md`](ProductReviews.md)

---

### 9. 👤 [Unique Username](UniqueUsername.md)

* **Domain Challenge**: Enforce global username uniqueness across all active accounts, manage account lifecycles (registration, handle changes, closure), and enforce a **3-day retention period** on released handles to prevent instant identity sniping.
* **DCB Solution**: Scopes consistency boundaries strictly to `username:{handle}`. `ChangeUsername` maps its input tag `new-username:{handle}` to the target tag `username:{handle}` via `[QueryTagParameters(..., From = "new-username")]`. Deciders validate handle availability and retention timestamps deterministically, emitting multi-event transactions (e.g. `UsernameReleased` + `UsernameClaimed`) atomically, while `CloseAccount` emits `AccountClosed`.
* **Key Endpoints**: `POST /unique-username/accounts`, `GET /unique-username/accounts/{username}`, `PATCH /unique-username/accounts/{username}`, `DELETE /unique-username/accounts/{username}`
* **Full Documentation**: [`UniqueUsername.md`](UniqueUsername.md)

---

## 📊 Summary Comparison Matrix

| Example | Primary Entities / Concepts | Dynamic Event Tags | Key Invariant Guaranteed | Documentation Link |
| :--- | :--- | :--- | :--- | :--- |
| **Bike Rental** | Bike, Member | `bike:{id}`, `member:{id}` | Max 2 rentals/member, bike availability, return ownership | [`BikeRental.md`](BikeRental.md) |
| **Course Subscriptions** | Course, Student | `course:{id}`, `student:{id}`, `course_name:{name}` | Course capacity ($N$), max 10 courses/student, unique course names | [`Edu.md`](Edu.md) |
| **Dynamic Product Price** | Product, Order, Cart | `order:{id}`, `product:{id}` | Checkout price verification, 10-min grace period, multi-item carts | [`DynamicProductPrice.md`](DynamicProductPrice.md) |
| **Invoice Number** | Invoice, Series | `invoice:{id}`, `series:{id}` | Strict gapless monotonic sequence ($N+1$) per series | [`InvoiceNumber.md`](InvoiceNumber.md) |
| **Library Loans** | Copy, Book, Member | `copy:{id}` plus derived `member:{id}`, `book:{id}` | Max 3 loans, max 2 renewals, suspension & reservation locks through chained reads | [`LibraryLoans.md`](LibraryLoans.md) |
| **Opt-In Token** | Email, OTP Code | `emailAddress:{email}`, `otp:{otp}` | Single-use OTP code, time-based expiration, zero Redis | [`OptInToken.md`](OptInToken.md) |
| **Prevent Record Duplication** | Command, Idempotency Token | `idempotencyToken:{token}` | Client command & reaction handler idempotency | [`PreventRecordDuplication.md`](PreventRecordDuplication.md) |
| **Product Reviews** | Product, Customer, Order | `product:{id}`, `customer:{id}` | 1 review per product/customer, verified purchase, delisting check | [`ProductReviews.md`](ProductReviews.md) |
| **Unique Username** | Username (account identity) | `username:{handle}` (`new-username:{handle}` maps to `username:{handle}`) | Global handle uniqueness, 3-day handle retention window | [`UniqueUsername.md`](UniqueUsername.md) |

---

## 🛠️ Core Technology Stack & Building Blocks

All examples in this repository leverage the core design patterns of the **Filin** library:

1. **Declarative Tag Attributes (`[EventTag]`)**: Commands and events declare domain tags via C# attributes, allowing Filin to form dynamic boundaries automatically.
2. **Pure Deciders (`IDecider<TCommand, TState>`)**: Business decision logic is encapsulated in pure, side-effect-free functions that accept a command and state, returning `DecideResult` (events or domain errors).
3. **Lightweight Projectors (`IProjector<TState>`)**: Projectors construct targeted decision states by reading only events matching the dynamic boundary tags.
4. **Chained Projectors (`IChainedProjector<TState>`)**: `[ChainedProjector]`, `[ChainStage]` and `[ChainStageTag]` compose independent stage projectors into a composite decision state, deriving later query tags from earlier stage state and appending with the accumulated query union plus the first-read checkpoint. See [Chained Reads](../chained-reads.md) and the [Library Loans](LibraryLoans.md) example.
5. **In-Memory Projections (`InMemoryOnly = true`)**: Examples mark one-shot or tiny projections (for example OTP/idempotency state or single-event views) with `[Projector(..., InMemoryOnly = true)]` when replaying their few small events from the event log is cheaper than loading and saving the projection in `IProjectionStore`. Larger or long-lived projections stay persisted, and `Playground.Web` still registers `AddProjectionStoreAdoNet()`. Chained descriptors are always in-memory only and never persist composite or stage chain state.
6. **FailFast Principle**: Projectors throw `UnexpectedEventTypeException` when encountering unhandled events, preventing silent state corruption. This exception is a custom playground exception derived from Filin's `ProjectorException`; define your own equivalent in your application.
7. **RFC 7807 ProblemDetails Integration**: `DomainErrors` map cleanly to HTTP `422 Unprocessable Entity` problem detail responses.