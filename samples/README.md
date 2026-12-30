# Filin samples

Each sample is a standalone solution under `samples/<Example>/` and is also built as part of the repository solution.

- [`QuickStart`](QuickStart/README.md) — compilable Getting Started application with a Minimal API host, PostgreSQL storage, and tests.
- [`BikeRental`](BikeRental/README.md) — bike lifecycle, member rental limits, and damaged returns.
- [`CourseSubscriptions`](CourseSubscriptions/README.md) — course capacity and per-student subscription limits.
- [`DynamicProductPrice`](DynamicProductPrice/README.md) — checkout price validation with a grace period for replaced prices.
- [`InvoiceNumber`](InvoiceNumber/README.md) — gapless invoice numbering.
- [`LibraryLoans`](LibraryLoans/README.md) — lending, renewals, suspension, reservations, and chained reads.
- [`OptInToken`](OptInToken/README.md) — single-use, expiring sign-up OTP.
- [`PreventRecordDuplication`](PreventRecordDuplication/README.md) — idempotent order placement.
- [`ProductReviews`](ProductReviews/README.md) — verified reviews with one review per customer and product.
- [`UniqueUsername`](UniqueUsername/README.md) — globally unique usernames with a retention period.

The nine DCB examples are domain-only: they contain events, commands, decision states, projectors, deciders, and scenario tests. Run one with:

```bash
dotnet test samples/BikeRental/BikeRental.slnx -c Release
```

See the [example documentation](../docs/en/examples/README.md) for the DCB models and scenarios.
