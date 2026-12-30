# Library Loans

[English](LibraryLoans.md) | [Русский](../../ru/examples/LibraryLoans.md)

Based on [dcb.events/examples/library-loans](https://dcb.events/examples/library-loans/). Sample: [`samples/LibraryLoans`](../../../samples/LibraryLoans/README.md).

## Challenge

- A copy can be lent only while it is available, and a member can borrow at most three copies.
- A loan can be renewed at most twice and only while the borrower is not suspended.
- A loan cannot be renewed while another member has reserved the book.
- Renewal scans only the copy; the borrower and book are discovered from the copy's state.

## DCB model

Events: `CopyAddedToCatalog`, `CopyLent`, `CopyReturned`, `LoanRenewed`, `MemberSuspended`, `MemberReinstated`, `BookReserved`, `ReservationCancelled`.

Commands: `AddCopyToCatalog`, `LendCopy`, `ReturnCopy`, `RenewLoan`, `SuspendMember`, `ReinstateMember`, `ReserveBook`, `CancelReservation`.

Projections: `CopyInCatalog`, `CopyBorrowerId`, `MemberLoanCount`, `CopyRenewals`, `MemberIsSuspended`, `CopyBookId`, `BookReservations`.

`RenewLoan(copyId)` reads copy state by `copy`, derives the borrower and book tags from it, then reads the member's suspension and the book's reservations. The three reads form one chained consistency boundary.

## Filin implementation

- Stage 1: `CopyLoanStateProjector` (`CopyLoanState`) reads copy events by `copy`.
- Stage 2: `MemberStatusStateProjector` reads member suspension by derived `member`.
- Stage 3: `BookReservationsStateProjector` reads reservations by derived `book`.
- `RenewLoanStateProjector` composes the stages with `[ChainStage]` and `[ChainStageTag(FromStage = 1, FromState = ...)]`.

Fixed tags use `[EventTag]` attributes; reservation events carry both `book` and `member` tags.

## Scenarios

The tests cover lending and returning copies, the three-copy limit, renewal limits, suspended borrowers, reservations, lending a copy again, and all chained-read renewal cases. See [Chained Reads](../chained-reads.md).

Run:

```bash
dotnet test samples/LibraryLoans/LibraryLoans.slnx -c Release
```
