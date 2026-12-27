# Dynamic Consistency Boundaries (DCB) Examples — Filin Implementation

This repository contains production-ready C# .NET implementations of all nine domain specification examples from [dcb.events/examples/](https://dcb.events/examples/), built with the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 The Paradigm Shift: Dynamic Consistency Boundaries vs. Aggregates

In traditional Event Sourcing and Domain-Driven Design (DDD), business invariants are enforced within fixed, static **Aggregate Roots**. While this model works well for single-entity lifecycles, real-world business rules frequently span **multiple entities, shared resources, or transient technical tokens**:

1. **Multi-Entity Invariants**: Enforcing a limit on active rentals per member while verifying bike availability.
2. **Global Uniqueness**: Guaranteeing unique usernames or course names without locking the entire user catalog.
3. **Relation Rules**: Ensuring a customer reviews a product only once, and only if they purchased it.
4. **Gapless Sequences**: Generating unbroken invoice numbers ($1, 2, 3...$) without database lock contention.
5. **Chained Lookups**: Discovering entity identifiers mid-transaction (e.g. looking up a borrower from a scanned copy barcode).

### Traditional Architectural Trade-Offs

Historically, developers were forced to choose between three problematic trade-offs:

- **Monolithic Aggregate Roots**: Grouping multiple entities into a single massive aggregate (e.g. `FleetAggregate`, `UniversityAggregate`, or `CatalogAggregate`). Under concurrent requests, optimistic concurrency exceptions skyrocket, severely degrading performance and throughput.
- **Eventual Consistency & Sagas**: Executing commands against individual aggregates independently and relying on asynchronous background process managers to issue compensating transactions (e.g. revoking a booking or canceling a loan after telling the user it succeeded).
- **Out-of-Band Database Locks**: Executing SQL `SELECT FOR UPDATE` queries or inserting into external key-value caches (such as Redis). This breaks Event Sourcing isolation guarantees, introduces dual-write vulnerabilities, and couples decision logic to relational storage engines.

### The Filin Solution: Dynamic Consistency Boundaries

The **Filin** library eliminates these trade-offs through **Dynamic Consistency Boundaries (DCB)**. Instead of rigid, static aggregate roots, consistency boundaries are formed **dynamically at runtime** based on declarative event tags assigned to commands and events.

When a command is executed, Filin queries only the event streams matching the declared tags, building a lightweight **Decision State** tailored specifically for that command. Unrelated entities execute completely in parallel without stream lock contention, while multi-entity invariants are guaranteed strongly consistent within their dynamic boundary.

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

## 🏛 Core Filin Building Blocks

Every domain example in this repository follows a clean, functional architecture:

- **Declarative Tag Attributes (`[EventTag]`)**: Commands and events declare affected domain tags via C# attributes (e.g. `[EventTag("bike")] BikeId`, `[EventTag("member")] MemberId`).
- **Specialized Decision States**: Lightweight read states containing only the data necessary to evaluate a specific command's business rules.
- **Pure Deciders (`IDecider<TCommand, TState>`)**: Pure, side-effect-free functions that evaluate command input against current decision state, returning explicit `DecideResult` instances (either emitted DCB events or domain errors).
- **FailFast Projectors**: Decision state projectors enforce strict schema integrity by throwing `UnexpectedEventTypeException` whenever an unhandled event type is encountered.
- **RFC 7807 ProblemDetails Integration**: Domain errors map directly to HTTP `422 Unprocessable Entity` problem details responses with strongly-typed URN type identifiers.

---

## 📁 Domain Examples Catalog

Below is the complete catalog of all nine DCB specification examples implemented in Filin.

### 1. 🚲 Bike Rental (`BikeRental`)

- **Challenge**: A bicycle rental service must enforce four simultaneous constraints:
  1. A bike can only be rented when available (not while rented or in repair).
  2. A member can have at most **2 active rentals** at any point in time.
  3. A bike can only be returned by the specific member who rented it.
  4. Returning a damaged bike must atomically transition its state to `InRepair` without leaving a transient window of availability.
- **Traditional Drawbacks**: A `FleetAggregate` creates severe lock contention. Separate `Bike` and `Member` aggregates allow two concurrent requests to exceed the 2-rental limit. Sagas introduce poor UX by revoking confirmed rentals asynchronously.
- **Filin DCB Solution**: `RentBike` declares tags for both `bike:{bikeId}` and `member:{memberId}`. Filin constructs a boundary covering both entities. `ReturnBikeDecider` handles damaged returns by atomically emitting two events (`BikeReturned` and `BikeSentToRepair`) in a single transaction.
- **REST Endpoints**:
  - `POST /bike-rental/bikes` — Add a bike (`201 Created`)
  - `POST /bike-rental/bikes/{bikeId}/rent` — Rent a bike (`201 Created`)
  - `POST /bike-rental/bikes/{bikeId}/return` — Return a bike (`200 OK`)
  - `POST /bike-rental/bikes/{bikeId}/send-to-repair` — Send bike to repair (`200 OK`)
  - `POST /bike-rental/bikes/{bikeId}/repair` — Complete bike repair (`200 OK`)
- **Full Documentation**: [`BikeRental.md`](../../docs/en/examples/BikeRental.md)

### 2. 🎓 Course Subscriptions (`Edu`)

- **Challenge**: A university course registration system must enforce:
  1. A course cannot accept more students than its maximum capacity ($N$).
  2. Course capacity ($N$) can be updated dynamically at any time.
  3. A student cannot be subscribed to more than **10 active courses**.
  4. A student cannot subscribe to the same course twice.
  5. Course names must remain globally unique across all active courses.
- **Traditional Drawbacks**: A monolithic `UniversityAggregate` locks the entire registration system during every enrollment. Eventual consistency allows overbooking, forcing painful course cancellations.
- **Filin DCB Solution**: `SubscribeStudentToCourse` tags events with `course:{courseId}` and `student:{studentId}`. `CreateCourse` enforces global name uniqueness by tagging events with `course_name:{name}`.
- **REST Endpoints**:
  - `GET /edu/courses` — Get all active courses (`200 OK`)
  - `POST /edu/courses` — Create a course with unique name (`201 Created`)
  - `POST /edu/courses/{courseId}/students` — Subscribe student (`200 OK`)
  - `POST /edu/students` — Register a student account (`201 Created`)
- **Full Documentation**: [`Edu.md`](../../docs/en/examples/Edu.md)

### 3. 🏷️ Dynamic Product Price (`DynamicProductPrice`)

- **Challenge**: An e-commerce checkout system must validate product prices during order placement:
  1. Orders must process using the price displayed to the customer.
  2. Product prices change frequently.
  3. When a price changes, previous prices remain valid during a configurable **10-minute grace period**.
  4. Multi-item shopping carts must validate dynamic prices across all items atomically.
- **Traditional Drawbacks**: Storing price changes and orders in a single `ProductAggregate` creates severe stream contention during sales. Read models must maintain complex temporal price histories solely for command validation.
- **Filin DCB Solution**: `OrderProducts` dynamically constructs tag parameters for every product in the shopping cart (`product:{productId1}`, `product:{productId2}`). The decision state evaluates effective grace periods deterministically, rejecting the entire cart atomically if any price is invalid or expired.
- **REST Endpoints**:
  - `POST /dynamic-product-price/products` — Register a product with initial price (`201 Created`)
  - `PUT /dynamic-product-price/products/{productId}/price` — Update price (`204 No Content`)
  - `POST /dynamic-product-price/orders` — Place shopping cart order (`201 Created`)
- **Full Documentation**: [`DynamicProductPrice.md`](../../docs/en/examples/DynamicProductPrice.md)

### 4. 🔢 Invoice Number (`InvoiceNumber`)

- **Challenge**: Financial and accounting regulations require issuing invoices with an **unbroken, gapless sequence** ($1, 2, 3...$). Duplicate invoice numbers and sequence gaps are strictly prohibited.
- **Traditional Drawbacks**: Global sequence aggregate locks serialize all invoice creation. Relational `AUTO_INCREMENT` columns leave permanent gaps when transactions abort or roll back.
- **Filin DCB Solution**: Commands tag events with `series:{seriesId}` and `invoice:{invoiceId}`. Filin loads only the last matching event (`CurrentMaxNumber`) or utilizes state snapshots to determine the next gapless number ($N + 1$) with $O(1)$ query performance. Independent series generate numbers in parallel.
- **REST Endpoints**:
  - `POST /invoicing/invoices` — Issue a new invoice with gapless sequence number (`201 Created`)
  - `GET /invoicing/invoices/{invoiceId}` — Retrieve invoice details (`200 OK`)
- **Full Documentation**: [`InvoiceNumber.md`](../../docs/en/examples/InvoiceNumber.md)

### 5. 📚 Library Loans (`LibraryLoans`)

- **Challenge**: A library system manages physical book copies, book titles, and members:
  1. A member can borrow at most **3 active copies**.
  2. A loan can be renewed at most **2 times**, provided the borrower is **not suspended** and the book title has **no active reservations**.
  3. **Chained Reads**: Scanning a barcode provides only `CopyId`. The borrower (`MemberId`) and book title (`BookId`) must be dynamically discovered from copy state before evaluating suspension and reservation invariants.
- **Traditional Drawbacks**: A `CopyAggregate` querying read models suffers from race conditions. A `BookAggregate` creates lock contention across all copies and fails to cover member suspension.
- **Filin DCB Solution**: `RenewLoan(CopyId, Now, Days)` declares only the `copy` tag. The `RenewLoanStateProjector` chain descriptor composes three independent stage projectors: stage 1 reads copy loan state from `copy:{copyId}`, stage 2 derives `member:{borrowerId}` from `CopyLoanState.BorrowerId`, and stage 3 derives `book:{bookId}` from `CopyLoanState.BookId`. StateManager executes the stages to a fixed point, captures the first-read checkpoint as the high watermark, and CommandHandler appends with the union of all stage queries as the append condition. The renewal request body contains only `days`: no member or book identifiers.
- **REST Endpoints**:
  - `POST /library-loans/copies` — Add copy to catalog (`201 Created`)
  - `PUT /library-loans/copies/{copyId}/loan` — Lend copy (`200 OK`)
  - `PATCH /library-loans/copies/{copyId}/loan` — Renew loan using only the copy identifier (`200 OK`)
  - `PUT /library-loans/books/{bookId}/reservations/{memberId}` — Reserve book work (`201 Created`)
  - `PUT /library-loans/members/{memberId}/suspension` — Set member suspension (`200 OK`)
- **Full Documentation**: [`LibraryLoans.md`](../../docs/en/examples/LibraryLoans.md)

### 6. 🔑 Opt-In Token (`OptInToken`)

- **Challenge**: Double opt-in registration requires validating short-lived One-Time Password (OTP) codes:
  1. OTP codes must match the pending sign-up request.
  2. OTP codes expire after a set duration (e.g. 60 minutes).
  3. OTP codes are strictly single-use.
- **Traditional Drawbacks**: Stateless JWTs cannot be revoked after a single use without a server-side blacklist. Relational token tables require scheduled background TTL cleanup jobs.
- **Filin DCB Solution**: Initiate sign-up appends an event tagged with `emailAddress:{email}` and `otp:{code}`. The boundary isolates the lifecycle of each specific OTP code. Once confirmed, `SignUpConfirmed` transitions `IsUsed` to true, instantly blocking double-confirmation without external database tables.
- **REST Endpoints**:
  - `POST /opt-in-token/sign-ups` — Initiate double opt-in (`201 CreatedAtRoute`)
  - `POST /opt-in-token/sign-ups/confirm` — Confirm sign-up with OTP code (`200 OK`)
- **Full Documentation**: [`OptInToken.md`](../../docs/en/examples/OptInToken.md)

### 7. 🛡️ Prevent Record Duplication (`PreventRecordDuplication`)

- **Challenge**: Guaranteeing idempotency in distributed APIs and background event handlers:
  1. Preventing duplicate executions caused by network retries or client resubmissions.
  2. Avoiding exposing internal domain entity identifiers (UUIDs) to client callers.
  3. **Reaction Idempotency**: Asynchronous event handlers reacting to domain events must safely handle process crashes and retries without emitting duplicate reaction events.
- **Traditional Drawbacks**: Storing idempotency tokens in Redis adds infrastructure overhead and TTL purging scripts. Exposing entity UUIDs creates security risks.
- **Filin DCB Solution**: Commands pass a client-generated token tagged as `idempotencyToken:{token}`. For event handlers, Filin derives a deterministic token from the handler name and sequence position (`reaction:{handler}:{sequencePosition}`). Token uniqueness is verified before evaluating domain rules.
- **REST Endpoints**:
  - `POST /prevent-record-duplication/orders` — Place order with idempotency token (`201 CreatedAtRoute`)
  - `GET /prevent-record-duplication/orders/{orderId}` — Get order details (`200 OK`)
- **Full Documentation**: [`PreventRecordDuplication.md`](../../docs/en/examples/PreventRecordDuplication.md)

### 8. ⭐ Product Reviews (`ProductReviews`)

- **Challenge**: Managing relationship constraints across Product, Customer, and Order entities:
  1. A customer can review a product at most once.
  2. Only customers who purchased the product (verified purchases) can review it.
  3. Delisted products can no longer accept reviews.
- **Traditional Drawbacks**: Storing reviews inside `ProductAggregate` causes write bottlenecks. Creating a `ReviewAggregate` per pair (`review-p1-c1`) handles single-review rules but loses strong consistency for purchase verification and delisting status.
- **Filin DCB Solution**: Events carry multi-entity tags (`product:{productId}` and `customer:{customerId}`). `ReviewProduct` constructs a dynamic boundary combining `OrderPlaced`, `ProductReviewed`, and `ProductDelisted` events matching those tags, achieving strong relation consistency without artificial relation aggregates.
- **REST Endpoints**:
  - `POST /product-reviews/orders` — Place an order (`201 Created`)
  - `POST /product-reviews/products/{productId}/reviews` — Create a product review (`201 Created`)
  - `DELETE /product-reviews/products/{productId}` — Delist a product (`204 No Content`)
- **Full Documentation**: [`ProductReviews.md`](../../docs/en/examples/ProductReviews.md)

### 9. 👤 Unique Username (`UniqueUsername`)

- **Challenge**: Enforcing global uniqueness for user handles in an event-sourced architecture:
  1. Every active account must claim a strictly unique handle.
  2. Changing a username or closing an account releases the old handle.
  3. **Retention Window**: Released handles remain locked in a **3-day retention period** before becoming available to other users.
- **Traditional Drawbacks**: Asynchronous read model checks suffer from race conditions under concurrent registrations. Dual-writing to a SQL unique table creates distributed transaction issues (2PC).
- **Filin DCB Solution**: Accounts are identified by their normalized username, and events are tagged with `username:{username}`. `ChangeUsername` maps its input tag `new-username:{handle}` to `username:{handle}` via `[QueryTagParameters(..., From = "new-username")]`. `RegisterAccountDecider` evaluates handle availability and the 3-day retention window (`ReleasedAt + 3 days >= Now`) deterministically inside the handle stream.
- **REST Endpoints**:
  - `POST /unique-username/accounts` — Register new account identified by username (`201 Created`)
  - `GET /unique-username/accounts/{username}` — Get account by username (`200 OK`)
  - `PATCH /unique-username/accounts/{username}` — Change username (`204 No Content`)
  - `DELETE /unique-username/accounts/{username}` — Close account (`204 No Content`)
- **Full Documentation**: [`UniqueUsername.md`](../../docs/en/examples/UniqueUsername.md)

---

## 📊 Architectural Comparison Matrix

| Example | Primary Invariants | Dynamic Tag Formula | Filin Key Feature |
| :--- | :--- | :--- | :--- |
| **BikeRental** | Max 2 rentals/member; Return ownership; Damaged returns | `bike:{id}` + `member:{id}` | Atomic multi-event returns (`BikeReturned` + `BikeSentToRepair`) |
| **Edu** | Student limit (10); Course capacity ($N$); Name uniqueness | `course:{id}` + `student:{id}` + `course_name:{name}` | Multi-boundary cross-entity validation & unique name tags |
| **DynamicProductPrice** | Displayed price check; 10-min grace period; Multi-product carts | `order:{id}` + `product:{id1}` + `product:{id2}` | Dynamic multi-product cart boundary & deterministic grace period |
| **InvoiceNumber** | Gapless monotonic sequence ($1, 2, 3...$); No gaps allowed | `series:{id}` + `invoice:{id}` | $O(1)$ last-event sequence loading per series |
| **LibraryLoans** | Loan limit (3); Max 2 renewals; Suspension check; Reservations | `copy:{id}` $\rightarrow$ `member:{id}` + `book:{id}` | Chained Reads discovering entity IDs from state |
| **OptInToken** | Single-use OTP code; 60-min expiration; No duplicates | `emailAddress:{email}` + `otp:{code}` | Zero-infrastructure OTP token stream lifecycle |
| **PreventRecordDuplication** | API idempotency; Reaction idempotency for background handlers | `idempotencyToken:{token}` / `reaction:{handler}:{seq}` | Derived sequence-based reaction tokens for crash recovery |
| **ProductReviews** | 1 review per customer/product; Verified purchase; Delisted check | `product:{id}` + `customer:{id}` | Multi-entity relation queries without artificial aggregates |
| **UniqueUsername** | Global handle uniqueness; Release on close; 3-day retention | `username:{name}` (+ `new-username:{name}` mapped via `From`) | Handle-scoped stream isolation, tag remapping & deterministic retention window |

---

## 💡 Summary of Benefits

Implementing domain logic with **Filin** and **Dynamic Consistency Boundaries** delivers four fundamental benefits over traditional Event Sourcing:

1. **Unrivaled Concurrency**: Unrelated entities execute completely in parallel without stream lock contention or global database bottlenecks.
2. **Strong Invariant Guarantees**: Multi-entity constraints, global uniqueness, gapless sequences, and relation rules are guaranteed strongly consistent within their dynamic boundary.
3. **Pure, Testable Domain Core**: Deciders and projectors remain pure, side-effect-free functions that are effortlessly unit-tested.
4. **Zero Infrastructure Overhead**: Eliminates out-of-band Redis caches, SQL unique tables, background TTL cleanup scripts, and complex saga orchestration.

---

## 🐳 Environment Configuration & Docker Setup

Before launching the application via Docker Compose, you must create a local `.env` file **in the root directory of the solution** by copying the template file:

```bash
# Execute this in the root directory of the solution
cp .env.example .env
```

### Environment Variables Overview (`.env`)

Open `.env` and fill in the required password variables. **Startup will fail if these are left empty or unset**:

| Variable | Description | Default / Example Value |
| :--- | :--- | :--- |
| `POSTGRES_PASSWORD` | Superuser password for the PostgreSQL database container | `change_me_strong_password` |
| `PGADMIN_PASSWORD` | Master password for the pgAdmin web interface | `change_me_pgadmin_password` |
| `PG_CRON_WORKER_PASSWORD` | Password for the `pg_cron` worker database user | `change_me_worker_password` |
| `EVENT_STORE_APP_PASSWORD` | Application user password for the Event Store schema | `change_me_app_password` |
| `PROJECTION_STORE_APP_PASSWORD` | Application user password for the Projection Store schema | `change_me_projection_store_app_password` |

### Optional Environment Settings

You can also customize database names, schema names, ports, and container images in `.env`:

```env
# Optional Database & Schema Settings
POSTGRES_DB=postgres
POSTGRES_USER=postgres
POSTGRES_PORT=5432
EVENT_STORE_DB=filin
EVENT_STORE_SCHEMA=event_store
PROJECTION_STORE_DB=filin
PROJECTION_STORE_SCHEMA=projection_store

# Optional pgAdmin Web Management Interface
PGADMIN_EMAIL=admin@local.dev
PGADMIN_PORT=5050

# Docker Base Image Override
POSTGRES_IMAGE=postgres:19
```

### Running the Services

After creating the `.env` file in the solution root directory, start all containers:

```bash
docker compose --env-file .env -f eng/docker/docker-compose.yml up -d
```

> **Note:** PostgreSQL initialization scripts create the service roles and set their passwords only on a fresh `pgdata` volume. If you change passwords in `.env` after the database has already been initialized, recreate the volume with `docker compose -f eng/docker/docker-compose.yml down -v` (or update the roles manually with `ALTER USER`) before restarting the services.
