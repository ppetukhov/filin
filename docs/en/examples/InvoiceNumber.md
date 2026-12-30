# Invoice Number

[English](InvoiceNumber.md) | [Русский](../../ru/examples/InvoiceNumber.md)

Based on [dcb.events/examples/invoice-number](https://dcb.events/examples/invoice-number/). Sample: [`samples/InvoiceNumber`](../../../samples/InvoiceNumber/README.md).

## Challenge

Create invoices with unique numbers that form an unbroken sequence: 1, 2, 3, and so on. The core problem is assigning the next number safely under concurrency without gaps or duplicates.

## Traditional approaches

- **Eventual consistency:** allocate numbers from an asynchronously updated read model or background worker; concurrent requests or failures can duplicate numbers or leave gaps that are hard to repair.
- **Dedicated storage:** use a relational sequence, an auto-increment column, or a key-value counter; rollbacks and crashes leave permanent gaps, and the sequence lives outside the event stream.
- **Reservation pattern:** reserve a number or a block of numbers, confirm it, and release or fail it later; this adds extra steps and latency, and can leak or permanently lose reserved numbers.

## DCB model

Event: `InvoiceCreated(invoiceNumber, data)`, tagged with `invoiceNumber`.

Command: `CreateInvoice(data)`.

Projection: untagged `NextInvoiceNumber`, initially 1. On each `InvoiceCreated` it becomes `invoiceNumber + 1`.

Because the projection is untagged, the command query matches every invoice event and the append condition fails if any invoice is created concurrently.

## Filin implementation

`NextInvoiceNumberProjector` is an untagged projector over `InvoiceCreated`. `CreateInvoice` has no tags, so `CreateInvoiceDecider` reads the next number from the projector state and falls back to 1 when there is no state. The event's `invoiceNumber` tag is declared with `[EventTag]`.

## Scenarios

The tests create the first invoice, create the second invoice after an existing one, and verify that the projector advances the next number.

Run:

```bash
dotnet test samples/InvoiceNumber/InvoiceNumber.slnx -c Release
```
