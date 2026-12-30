# DCB Examples

[English](README.md) | [Русский](../../ru/examples/README.md)

Nine domain examples based on [dcb.events/examples](https://dcb.events/examples/), implemented with Filin. Each example is a standalone solution under [`samples/`](../../../samples/README.md) and is also compiled with the repository solution.

The examples are domain-only: events, commands, decision states, projectors, deciders, and scenario tests. They do not require HTTP, PostgreSQL, or Docker. [`QuickStart`](../../../samples/QuickStart/README.md) remains the end-to-end Minimal API and PostgreSQL sample.

| Example | Problem | Dynamic tags |
| --- | --- | --- |
| [Bike Rental](BikeRental.md) | Bike lifecycle, rental limits, damaged returns | `bike`, `member` |
| [Course Subscriptions](CourseSubscriptions.md) | Course capacity and student subscription limits | `course`, `student` |
| [Dynamic Product Price](DynamicProductPrice.md) | Displayed price validation and grace period | `product`, `priceChange` |
| [Invoice Number](InvoiceNumber.md) | Gapless invoice sequence | `invoiceNumber` |
| [Library Loans](LibraryLoans.md) | Loans, renewals, suspension, reservations, chained reads | `copy` → `member`, `book` |
| [Opt-In Token](OptInToken.md) | Single-use expiring OTP | `emailAddress`, `otp` |
| [Prevent Record Duplication](PreventRecordDuplication.md) | Idempotent order placement | `idempotencyToken`, `orderId` |
| [Product Reviews](ProductReviews.md) | Verified reviews, one per customer and product | `product`, `customer` |
| [Unique Username](UniqueUsername.md) | Global username uniqueness and retention | `username` |

Run an example with its solution:

```bash
dotnet test samples/BikeRental/BikeRental.slnx -c Release
```

Each example follows the same Filin shape:

- commands and events declare tags with `[EventTag]` attributes;
- projectors build only the decision state needed by the command;
- deciders validate invariants and return events or a domain error;
- scenario tests reproduce the scenarios from dcb.events without infrastructure.
