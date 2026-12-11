using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

using Filin;

using LibraryLoans.ReadModels;
using LibraryLoans.UseCases;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

using Playground.Web.Extensions;

using static Microsoft.AspNetCore.Http.TypedResults;

namespace LibraryLoans;

static class LibraryLoansEndpoints
{
    /// <summary>
    /// Maps Library Loans REST API endpoints.
    /// </summary>
    public static IEndpointRouteBuilder MapLibraryLoansEndpoints(this IEndpointRouteBuilder builder)
    {
        var root = builder.MapGroup("library-loans").WithTags("Library Loans");
        var copies = root.MapGroup("copies");
        var copy = copies.MapGroup("{copyId}");
        var books = root.MapGroup("books");
        var book = books.MapGroup("{bookId}");
        var reservation = book.MapGroup("reservations/{memberId}").WithTags("Library Loans - Reservations");
        var members = root.MapGroup("members").WithTags("Library Loans - Members");
        var member = members.MapGroup("{memberId}");

        // Feature 1: Lending copies
        _ = copies.MapGet("/", async Task<Ok<CopiesView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllCopies, CopiesView>(new(), ct).ConfigureAwait(false);
            return Ok(res ?? new CopiesView());
        })
        .WithName("GetAllCopies")
        .WithSummary("Get all physical book copies in catalog")
        .WithDescription("Returns the full collection of book copy view models. Returns an empty collection when no copies exist.");

        _ = copies.MapPost("/", async Task<Results<Created, ProblemHttpResult>> (
                [FromBody] AddCopyRequest req, IMediator mediator, CancellationToken ct) =>
        {
            var res = await mediator.ExecuteAsync<AddCopyToCatalog, AddCopyState>(new(req.CopyId, req.BookId), ct).ConfigureAwait(false);
            return res.IsSuccess ? Created() : Problem(res.Error);
        })
        .WithName("AddCopyToCatalog")
        .WithSummary("Add a physical copy to catalog")
        .WithDescription("Adds a copy to the catalog. Rejects if the copy is already in catalog.");

        _ = copy.MapGet("/", async Task<Results<Ok<CopyView>, NotFound>> (
                [Description("Unique barcode identifier of the physical copy (e.g., 'copy-100-123')")] CopyId copyId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var result = await mediator.QueryAsync<GetCopy, CopyView>(new(copyId), ct).ConfigureAwait(false);
            return result is null ? NotFound() : Ok(result);
        })
        .WithName("GetCopy")
        .WithSummary("Get a physical copy by barcode identifier")
        .WithDescription("Returns information about a physical copy by its barcode identifier (CopyId).");

        _ = copy.MapPut("/loan", async Task<Results<Ok<LoanResponse>, ProblemHttpResult>> (
                [Description("Unique barcode identifier of the physical copy (e.g., 'copy-100-123')")] CopyId copyId,
                [FromBody] LendCopyRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var now = timeProvider.GetUtcNow();
            var dueDate = DateOnly.FromDateTime(now.UtcDateTime.AddDays(req.Days));

            var res = await mediator.ExecuteAsync<LendCopy, LendCopyState>(new(copyId, req.MemberId, dueDate), ct).ConfigureAwait(false);
            return res.IsSuccess ? Ok(new LoanResponse(copyId, req.MemberId, res.State.DueDate!.Value)) : Problem(res.Error);
        })
        .WithName("LendCopy")
        .WithSummary("Lend a copy to a member")
        .WithDescription("Lends an available copy. Rejects if member holds 3+ active loans.");

        _ = copy.MapDelete("/loan", async Task<Results<NoContent, ProblemHttpResult>> (
                [Description("Unique barcode identifier of the physical copy (e.g., 'copy-100-123')")] CopyId copyId,
                [FromBody] ReturnCopyRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.ExecuteAsync<ReturnCopy, ReturnCopyState>(new(copyId, req.MemberId), ct).ConfigureAwait(false);
            return res.IsSuccess ? NoContent() : Problem(res.Error);
        })
        .WithName("ReturnCopy")
        .WithSummary("Return a lent copy")
        .WithDescription("Returns a lent copy. Verifies copy was borrowed by the specified member.");

        _ = books.MapGet("/", async Task<Ok<BooksView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllBooks, BooksView>(new(), ct).ConfigureAwait(false);
            return Ok(res ?? new BooksView());
        })
        .WithName("GetAllBooks")
        .WithSummary("Get all registered book works and active reservations")
        .WithDescription("Returns the full collection of book work view models with active reservations.");

        _ = book.MapGet("/", async Task<Results<Ok<BookView>, NotFound>> (
                [Description("Unique book title/ISBN identifier (e.g., 'book-978-0134494166')")] BookId bookId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var result = await mediator.QueryAsync<GetBook, BookView>(new(bookId), ct).ConfigureAwait(false);
            return result is null ? NotFound() : Ok(result);
        })
        .WithName("GetBook")
        .WithSummary("Get book work details and active reservations")
        .WithDescription("Returns detailed information for a book title, including its current reservation queue.");

        // Feature 2: Renewing loans
        _ = copy.MapPatch("/loan", async Task<Results<Ok<LoanResponse>, ProblemHttpResult>> (
                [Description("Unique barcode identifier of the physical copy (e.g., 'copy-100-123')")] CopyId copyId,
                [FromBody] RenewLoanRequest req,
                IMediator mediator,
                TimeProvider timeProvider,
                CancellationToken ct) =>
        {
            var cp = await mediator.QueryAsync<GetCopy, CopyView>(new(copyId), ct).ConfigureAwait(false);

            if (cp is null)
            {
                return Problem(DomainErrors.Copy.NotExists(copyId).Error);
            }

            if (cp.BorrowerId is null)
            {
                return Problem(DomainErrors.Copy.NotLent(copyId).Error);
            }

            var now = timeProvider.GetUtcNow();

            var command = new RenewLoan(copyId, cp.BorrowerId.Value, cp.BookId, now, req.Days);
            var res = await mediator.ExecuteAsync<RenewLoan, RenewLoanState>(command, ct).ConfigureAwait(false);
            return res.IsSuccess
                ? Ok(new LoanResponse(copyId, res.State.BorrowerId!.Value, res.State.DueDate!.Value))
                : Problem(res.Error);
        })
        .WithName("RenewLoan")
        .WithSummary("Renew an active book loan")
        .WithDescription("Renews an active loan. Verifies that renewal count <= 2, borrower is not suspended, and no active reservations exist.");

        // Feature 3: Reservations
        _ = reservation.MapPut("/", async Task<Results<Created, ProblemHttpResult>> (
                [Description("Unique book title/ISBN identifier (e.g., 'book-978-0134494166')")] BookId bookId,
                [Description("Unique member library card identifier (e.g., 'member-john-123')")] MemberId memberId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.ExecuteAsync<ReserveBook, ReserveBookState>(new(bookId, memberId), ct).ConfigureAwait(false);
            return res.IsSuccess ? Created() : Problem(res.Error);
        })
        .WithName("ReserveBook")
        .WithSummary("Reserve a book work")
        .WithDescription("Places a reservation on the book work by MemberId.");

        _ = reservation.MapDelete("/", async Task<Results<Ok, ProblemHttpResult>> (
                [Description("Unique book title/ISBN identifier (e.g., 'book-978-0134494166')")] BookId bookId,
                [Description("Unique member library card identifier (e.g., 'member-john-123')")] MemberId memberId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var result = await mediator.ExecuteAsync<CancelReservation, ReserveBookState>(new(bookId, memberId), ct).ConfigureAwait(false);

            return result.IsSuccess
                ? Ok()
                : Problem(result.Error);
        })
        .WithName("CancelReservation")
        .WithSummary("Cancel a book reservation")
        .WithDescription("Cancels an existing reservation for a book title on behalf of a member.");

        _ = members.MapGet("/", async Task<Ok<MembersView>> (
                IMediator mediator,
                CancellationToken ct) =>
        {
            var res = await mediator.QueryAsync<GetAllMembers, MembersView>(new(), ct).ConfigureAwait(false);
            return Ok(res ?? new MembersView());
        })
        .WithName("GetAllMembers")
        .WithSummary("Get all library members")
        .WithDescription("Returns the full collection of member view models including status and active loans.");

        _ = member.MapGet("/", async Task<Results<Ok<MemberView>, NotFound>> (
                [Description("Unique member library card identifier (e.g., 'member-john-123')")] MemberId memberId,
                IMediator mediator,
                CancellationToken ct) =>
        {
            var result = await mediator.QueryAsync<GetMember, MemberView>(new(memberId), ct).ConfigureAwait(false);
            return result is null ? NotFound() : Ok(result);
        })
        .WithName("GetMember")
        .WithSummary("Get member account details and active loans")
        .WithDescription("Returns profile information for a library member, including their active loans and suspension flag.");

        _ = member.MapPut("/suspension", async Task<Results<Ok, ProblemHttpResult>> (
                [Description("Unique member library card identifier (e.g., 'member-john-123')")] MemberId memberId,
                [FromBody] IsSuspendRequest req,
                IMediator mediator,
                CancellationToken ct) =>
        {
            if (req.IsSuspended)
            {
                var result = await mediator.ExecuteAsync<SuspendMember, MemberStatusState>(new(memberId), ct).ConfigureAwait(false);
                return result.IsSuccess ? Ok() : Problem(result.Error);
            }
            else
            {
                var result = await mediator.ExecuteAsync<ReinstateMember, MemberStatusState>(new(memberId), ct).ConfigureAwait(false);
                return result.IsSuccess ? Ok() : Problem(result.Error);
            }
        })
        .WithName("SetMemberSuspension")
        .WithSummary("Set member suspension status")
        .WithDescription("Suspends (true) or reinstates (false) a member's borrowing privileges.");

        return builder;
    }

    static ProblemHttpResult Problem(DomainRuleError err) => err.Problem("library-loans");
}

#pragma warning disable CA1515 // Consider making public types internal

/// <summary>
/// Request payload for adding a new book copy to the library catalog.
/// </summary>
/// <param name="CopyId">The unique barcode identifier of the physical copy.</param>
/// <param name="BookId">The unique identifier of the book title/work.</param>
public sealed record AddCopyRequest(CopyId CopyId, BookId BookId);

/// <summary>
/// Request payload for lending an available copy to a member.
/// </summary>
/// <param name="MemberId">The unique identifier of the member borrowing the copy.</param>
/// <param name="Days">The loan duration in days (must be greater than 0).</param>
public sealed record LendCopyRequest(MemberId MemberId, [Range(1, int.MaxValue)] int Days);

/// <summary>
/// Request payload for returning a lent copy.
/// </summary>
/// <param name="MemberId">The unique identifier of the member returning the copy.</param>
public sealed record ReturnCopyRequest(MemberId MemberId);

/// <summary>Response payload representing a loan confirmation.</summary>
/// <param name="CopyId">The identifier of the lent copy.</param>
/// <param name="MemberId">The identifier of the borrowing member.</param>
/// <param name="DueDate">The return due date for the copy.</param>
public sealed record LoanResponse(CopyId CopyId, MemberId MemberId, DateOnly DueDate);

/// <summary>
/// Request payload for renewing an active book loan.
/// </summary>
/// <param name="Days">The loan duration in days (must be greater than 0).</param>
public sealed record RenewLoanRequest([Range(1, int.MaxValue)] int Days);

/// <summary>
/// Request payload for setting a member's suspension status.
/// </summary>
/// <param name="IsSuspended"><c>true</c> to suspend borrowing privileges; <c>false</c> to reinstate privileges.</param>
public sealed record IsSuspendRequest(bool IsSuspended);

#pragma warning restore CA1515 // Consider making public types internal
