using Filin;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void Lend_an_available_copy()
    {
        var state = BuildLendingState(
            new V1.CopyAddedToCatalog("c1", "b1"));

        var result = LendCopyDecider.Decide(new LendCopy("c1", "m1"), state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.CopyLent>(result[0].Payload);
        Assert.Equal(("c1", "m1"), (evt.CopyId, evt.MemberId));
    }

    [Fact]
    public void Lend_a_copy_that_is_not_in_the_catalog()
    {
        var result = LendCopyDecider.Decide(new LendCopy("c1", "m1"), new LendingState());

        Assert.True(result.IsFailure);
        Assert.Equal("COPY_NOT_IN_CATALOG", result.Error.Code);
    }

    [Fact]
    public void Lend_a_copy_that_is_lent()
    {
        var state = BuildLendingState(
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m2"));

        var result = LendCopyDecider.Decide(new LendCopy("c1", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("COPY_NOT_AVAILABLE", result.Error.Code);
    }

    [Fact]
    public void Lend_a_returned_copy()
    {
        var state = BuildLendingState(
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m2"),
            new V1.CopyReturned("c1", "m2"));

        var result = LendCopyDecider.Decide(new LendCopy("c1", "m1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.CopyLent>(result[0].Payload);
    }

    [Fact]
    public void Lend_a_fourth_copy()
    {
        var state = BuildLendingState(
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyAddedToCatalog("c2", "b2"),
            new V1.CopyAddedToCatalog("c3", "b3"),
            new V1.CopyAddedToCatalog("c4", "b4"),
            new V1.CopyLent("c1", "m1"),
            new V1.CopyLent("c2", "m1"),
            new V1.CopyLent("c3", "m1"));

        var result = LendCopyDecider.Decide(new LendCopy("c4", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("MEMBER_TOO_MANY_LOANS", result.Error.Code);
    }

    [Fact]
    public void Return_a_lent_copy()
    {
        var state = BuildLendingState(
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"));

        var result = ReturnCopyDecider.Decide(new ReturnCopy("c1", "m1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.CopyReturned>(result[0].Payload);
    }

    [Fact]
    public void Return_a_copy_that_is_not_lent()
    {
        var state = BuildLendingState(new V1.CopyAddedToCatalog("c1", "b1"));

        var result = ReturnCopyDecider.Decide(new ReturnCopy("c1", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("COPY_NOT_LENT", result.Error.Code);
    }

    [Fact]
    public void Return_a_copy_lent_to_another_member()
    {
        var state = BuildLendingState(
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m2"));

        var result = ReturnCopyDecider.Decide(new ReturnCopy("c1", "m1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("COPY_LENT_TO_ANOTHER_MEMBER", result.Error.Code);
    }

    [Fact]
    public void Renew_a_loan()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.LoanRenewed>(result[0].Payload);
    }

    [Fact]
    public void Renew_a_copy_that_is_not_lent()
    {
        var state = BuildRenewState("c1", new V1.CopyAddedToCatalog("c1", "b1"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("COPY_NOT_LENT", result.Error.Code);
    }

    [Fact]
    public void Renew_a_loan_a_third_time()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.LoanRenewed("c1"),
            new V1.LoanRenewed("c1"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("LOAN_ALREADY_RENEWED_TWICE", result.Error.Code);
    }

    [Fact]
    public void Renew_a_loan_of_a_suspended_member()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.MemberSuspended("m1"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("MEMBER_SUSPENDED", result.Error.Code);
    }

    [Fact]
    public void Renew_a_loan_while_another_member_is_suspended()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.MemberSuspended("m2"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.LoanRenewed>(result[0].Payload);
    }

    [Fact]
    public void Renew_a_copy_that_was_lent_again()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.LoanRenewed("c1"),
            new V1.LoanRenewed("c1"),
            new V1.CopyReturned("c1", "m1"),
            new V1.CopyLent("c1", "m2"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.LoanRenewed>(result[0].Payload);
    }

    [Fact]
    public void Renew_a_loan_of_a_reserved_book()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.BookReserved("b1", "m2"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsFailure);
        Assert.Equal("BOOK_IS_RESERVED", result.Error.Code);
    }

    [Fact]
    public void Renew_a_loan_after_the_reservation_was_cancelled()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.BookReserved("b1", "m2"),
            new V1.ReservationCancelled("b1", "m2"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.LoanRenewed>(result[0].Payload);
    }

    [Fact]
    public void Renew_a_loan_while_another_book_is_reserved()
    {
        var state = BuildRenewState(
            "c1",
            new V1.CopyAddedToCatalog("c1", "b1"),
            new V1.CopyLent("c1", "m1"),
            new V1.BookReserved("b2", "m2"));

        var result = RenewLoanDecider.Decide(new RenewLoan("c1"), state);

        Assert.True(result.IsSuccess);
        Assert.IsType<V1.LoanRenewed>(result[0].Payload);
    }

    [Fact]
    public void Reserve_and_cancel_a_book()
    {
        var reserved = ReserveBookDecider.Decide(new ReserveBook("b1", "m1"), new BookReservationsState());
        Assert.True(reserved.IsSuccess);

        var state = new BookReservationsState();
        state = BookReservationsStateProjector.Project(CreateSequenced(reserved[0].Payload, 1), state);

        var cancelled = CancelReservationDecider.Decide(new CancelReservation("b1", "m1"), state);
        Assert.True(cancelled.IsSuccess);
        Assert.IsType<V1.ReservationCancelled>(cancelled[0].Payload);
    }

    static LendingState BuildLendingState(params object[] events)
    {
        var state = new LendingState();

        foreach (var evt in events)
        {
            state = LendingStateProjector.Project(CreateSequenced(evt, 1), state);
        }

        return state;
    }

    static RenewLoanState BuildRenewState(string copyId, params object[] events)
    {
        var copy = new CopyLoanState();
        var position = 1;

        foreach (var evt in events)
        {
            var matchesCopy = evt switch
            {
                V1.CopyAddedToCatalog e => e.CopyId == copyId,
                V1.CopyLent e => e.CopyId == copyId,
                V1.CopyReturned e => e.CopyId == copyId,
                V1.LoanRenewed e => e.CopyId == copyId,
                _ => false
            };

            if (matchesCopy)
            {
                copy = CopyLoanStateProjector.Project(CreateSequenced(evt, position++), copy);
            }
        }

        var member = new MemberStatusState();
        var book = new BookReservationsState();

        foreach (var evt in events)
        {
            if (copy.BorrowerId is not null && evt is V1.MemberSuspended or V1.MemberReinstated)
            {
                var memberId = evt switch
                {
                    V1.MemberSuspended e => e.MemberId,
                    V1.MemberReinstated e => e.MemberId,
                    _ => null
                };

                if (memberId == copy.BorrowerId)
                {
                    member = MemberStatusStateProjector.Project(CreateSequenced(evt, position++), member);
                }
            }

            if (copy.BookId is not null && evt is V1.BookReserved or V1.ReservationCancelled)
            {
                var bookId = evt switch
                {
                    V1.BookReserved e => e.BookId,
                    V1.ReservationCancelled e => e.BookId,
                    _ => null
                };

                if (bookId == copy.BookId)
                {
                    book = BookReservationsStateProjector.Project(CreateSequenced(evt, position++), book);
                }
            }
        }

        return new RenewLoanState { Copy = copy, Member = member, Book = book };
    }

    static DcbEventSequenced CreateSequenced(object payload, int position) => new(
        new EventPosition((ulong)position),
        DateTimeOffset.UtcNow,
        new DcbEvent
        {
            EventType = new EventType(payload.GetType().Name),
            Payload = payload
        });
}
