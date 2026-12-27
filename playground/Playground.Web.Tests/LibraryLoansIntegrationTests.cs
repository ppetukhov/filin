using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

using LibraryLoans.ReadModels;

using Playground.Web.Tests;

using ValueObjects;

namespace LibraryLoans.Tests;

/// <summary>
/// Integration tests verifying end-to-end API workflows and business rule invariants for the Library Loans domain.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="LibraryLoansIntegrationTests"/> class.
/// </remarks>
/// <param name="factory">The WebApplicationFactory / DockerComposeFixture for the test server.</param>
[Trait("Category", "Integration")]
public sealed class LibraryLoansIntegrationTests(DockerComposeFixture factory)
{
    readonly HttpClient _client = factory.Client;
    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters =
        {
            new JsonStringEnumConverter(),
            new ValueObjectJsonConverter()
        }
    };

    #region Feature 1: Copy Catalog & Lending Workflow

    [Fact]
    public async Task AddCopy_ShouldReturn201Created_WhenCopyIsNew()
    {
        // Arrange
        var copyId = new CopyId($"copy-add-{Guid.NewGuid():N}");
        var bookId = new BookId($"book-add-{Guid.NewGuid():N}");
        var request = new AddCopyRequest(copyId, bookId);

        // Act
        var response = await _client.PostAsJsonAsync("/library-loans/copies", request, JsonOptions, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var copyView = await GetCopyAsync(copyId);
        Assert.NotNull(copyView);
        Assert.Equal(copyId, copyView.Id);
        Assert.Equal(bookId, copyView.BookId);
        Assert.Null(copyView.BorrowerId);
        Assert.Null(copyView.DueDate);
    }

    [Fact]
    public async Task AddCopy_ShouldReturn422UnprocessableEntity_WhenCopyAlreadyExists()
    {
        // Arrange
        var (copyId, bookId) = await CreateCopyInCatalogAsync("copy-duplicate");
        var duplicateRequest = new AddCopyRequest(copyId, bookId);

        // Act
        var response = await _client.PostAsJsonAsync("/library-loans/copies", duplicateRequest, JsonOptions, TestContext.Current.CancellationToken);

        // Assert (RFC 7807 ProblemDetails)
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:copy_already_exists", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task LendCopy_ShouldReturn200OK_AndSetDueDate_WhenCopyIsAvailable()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-lend-ok");
        var memberId = new MemberId($"member-{Guid.NewGuid():N}");

        // Act
        var response = await LendCopyAsync(copyId, memberId, days: 14);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var loanResponse = await response.Content.ReadFromJsonAsync<LoanResponse>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.NotNull(loanResponse);
        Assert.Equal(copyId, loanResponse.CopyId);
        Assert.Equal(memberId, loanResponse.MemberId);

        var updatedCopy = await GetCopyAsync(copyId);
        Assert.Equal(memberId, updatedCopy.BorrowerId);
        Assert.NotNull(updatedCopy.DueDate);
    }

    [Fact]
    public async Task LendCopy_ShouldReturn422UnprocessableEntity_WhenCopyIsAlreadyLent()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-already-lent");
        var member1 = new MemberId($"member1-{Guid.NewGuid():N}");
        var member2 = new MemberId($"member2-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, member1);

        // Act: Second member attempts to borrow the same copy
        var response = await LendCopyAsync(copyId, member2);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:copy_already_lent", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task LendCopy_ShouldReturn422UnprocessableEntity_WhenMemberExceedsMaximumLoanLimit()
    {
        // Arrange: Max concurrent loans limit is 3
        var memberId = new MemberId($"member-limit-{Guid.NewGuid():N}");
        var (copy1, _) = await CreateCopyInCatalogAsync("copy-lim-1");
        var (copy2, _) = await CreateCopyInCatalogAsync("copy-lim-2");
        var (copy3, _) = await CreateCopyInCatalogAsync("copy-lim-3");
        var (copy4, _) = await CreateCopyInCatalogAsync("copy-lim-4");

        await LendCopyAsync(copy1, memberId);
        await LendCopyAsync(copy2, memberId);
        await LendCopyAsync(copy3, memberId);

        // Act: Attempt to lend 4th copy to member
        var response = await LendCopyAsync(copy4, memberId);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:member_too_many_loans", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task ReturnCopy_ShouldReturn24NoContent_WhenReturnedByBorrower()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-return-ok");
        var memberId = new MemberId($"member-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, memberId);

        // Act
        var response = await ReturnCopyAsync(copyId, memberId);

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updatedCopy = await GetCopyAsync(copyId);
        Assert.Null(updatedCopy.BorrowerId);
        Assert.Null(updatedCopy.DueDate);
    }

    [Fact]
    public async Task ReturnCopy_ShouldReturn422UnprocessableEntity_WhenReturnedByDifferentMember()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-return-mismatch");
        var borrowerId = new MemberId($"borrower-{Guid.NewGuid():N}");
        var otherMemberId = new MemberId($"other-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, borrowerId);

        // Act: Non-borrowing member attempts to return copy
        var response = await ReturnCopyAsync(copyId, otherMemberId);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:copy_borrower_mismatch", problem.GetProperty("type").GetString());
    }

    #endregion

    #region Feature 2: Loan Renewals & Member Suspensions

    [Fact]
    public async Task RenewLoan_ShouldReturn200OK_AndExtendDueDate_WhenValid()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-renew-ok");
        var memberId = new MemberId($"member-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, memberId, days: 14);
        var initialCopy = await GetCopyAsync(copyId);

        // Act
        var response = await RenewLoanAsync(copyId, days: 7);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var renewResult = await response.Content.ReadFromJsonAsync<LoanResponse>(JsonOptions, TestContext.Current.CancellationToken);
        Assert.NotNull(renewResult);
        Assert.Equal(copyId, renewResult.CopyId);
        Assert.Equal(memberId, renewResult.MemberId);
        Assert.True(renewResult.DueDate > initialCopy.DueDate);
    }

    [Fact]
    public async Task RenewLoan_ShouldReturn422UnprocessableEntity_WhenCopyIsNotLent()
    {
        // Arrange: copy exists in catalog but has no active loan
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-renew-not-lent");

        // Act: Attempt renewal using only the copy identifier
        var response = await RenewLoanAsync(copyId, days: 7);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:copy_not_lent", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task RenewLoan_ShouldReturn200OK_WhenSuspendedMemberIsReinstated()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-renew-reinstated");
        var memberId = new MemberId($"member-reinstated-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, memberId);
        await SetMemberSuspensionAsync(memberId, isSuspended: true);
        await SetMemberSuspensionAsync(memberId, isSuspended: false);

        // Act: Member status stage is derived from the copy borrower and allows renewal
        var response = await RenewLoanAsync(copyId, days: 7);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RenewLoan_ShouldReturn422UnprocessableEntity_WhenRenewedMoreThanTwice()
    {
        // Arrange: Max renewal limit is 2
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-renew-limit");
        var memberId = new MemberId($"member-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, memberId);

        // Renewal 1
        var r1 = await RenewLoanAsync(copyId, 7);
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);

        // Renewal 2
        var r2 = await RenewLoanAsync(copyId, 7);
        Assert.Equal(HttpStatusCode.OK, r2.StatusCode);

        // Act: Attempt 3rd renewal
        var r3 = await RenewLoanAsync(copyId, 7);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r3.StatusCode);

        var problem = await r3.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:loan_already_renewed_twice", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task RenewLoan_ShouldReturn422UnprocessableEntity_WhenBorrowerIsSuspended()
    {
        // Arrange
        var (copyId, _) = await CreateCopyInCatalogAsync("copy-renew-suspended");
        var memberId = new MemberId($"member-suspended-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, memberId);
        await SetMemberSuspensionAsync(memberId, isSuspended: true);

        // Act: Attempt renewal for suspended member
        var response = await RenewLoanAsync(copyId, 7);

        // Assert
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:member_suspended", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task SetMemberSuspension_ShouldSuspendAndReinstateMember()
    {
        // Arrange
        var memberId = new MemberId($"member-status-{Guid.NewGuid():N}");

        // Act 1: Suspend member
        await SetMemberSuspensionAsync(memberId, isSuspended: true);

        // Assert 1
        var suspendedMember = await GetMemberAsync(memberId);
        Assert.True(suspendedMember.IsSuspended);

        // Act 2: Reinstate member
        await SetMemberSuspensionAsync(memberId, isSuspended: false);

        // Assert 2
        var reinstatedMember = await GetMemberAsync(memberId);
        Assert.False(reinstatedMember.IsSuspended);
    }

    #endregion

    #region Feature 3: Reservations & Chained Read Invariants

    [Fact]
    public async Task ReserveBook_ShouldPlaceAndCancelReservation()
    {
        // Arrange
        var bookId = new BookId($"book-res-{Guid.NewGuid():N}");
        var memberId = new MemberId($"member-res-{Guid.NewGuid():N}");

        // Act 1: Reserve book
        await ReserveBookAsync(bookId, memberId);

        // Assert 1
        var bookView = await GetBookAsync(bookId);
        Assert.Contains(memberId, bookView.ReservingMemberIds);

        // Act 2: Cancel reservation
        await CancelReservationAsync(bookId, memberId);

        // Assert 2
        var updatedBookView = await GetBookAsync(bookId);
        Assert.DoesNotContain(memberId, updatedBookView.ReservingMemberIds);
    }

    [Fact]
    public async Task RenewLoan_ShouldReturn422UnprocessableEntity_WhenBookHasActiveReservations()
    {
        // Arrange
        var (copyId, bookId) = await CreateCopyInCatalogAsync("copy-renew-reserved");
        var borrowerId = new MemberId($"borrower-{Guid.NewGuid():N}");
        var reservingMemberId = new MemberId($"reserving-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, borrowerId);
        await ReserveBookAsync(bookId, reservingMemberId);

        // Act: Attempt to renew loan while book is reserved
        var response = await RenewLoanAsync(copyId, 7);

        // Assert: Chained read detects reservation for bookId resolved via copyId
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("urn:library-loans:error:book_is_reserved", problem.GetProperty("type").GetString());
    }

    [Fact]
    public async Task RenewLoan_ShouldSucceed_AfterBookReservationIsCancelled()
    {
        // Arrange
        var (copyId, bookId) = await CreateCopyInCatalogAsync("copy-renew-unreserved");
        var borrowerId = new MemberId($"borrower-{Guid.NewGuid():N}");
        var reservingMemberId = new MemberId($"reserving-{Guid.NewGuid():N}");

        await LendCopyAsync(copyId, borrowerId);
        await ReserveBookAsync(bookId, reservingMemberId);

        // Cancel reservation
        await CancelReservationAsync(bookId, reservingMemberId);

        // Act: Renew loan after reservation cancellation
        var response = await RenewLoanAsync(copyId, 7);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    #endregion

    #region Helpers

    async Task<(CopyId CopyId, BookId BookId)> CreateCopyInCatalogAsync(string prefix)
    {
        var copyId = new CopyId($"{prefix}-copy-{Guid.NewGuid():N}");
        var bookId = new BookId($"{prefix}-book-{Guid.NewGuid():N}");
        var request = new AddCopyRequest(copyId, bookId);

        var response = await _client.PostAsJsonAsync("/library-loans/copies", request, JsonOptions, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();

        return (copyId, bookId);
    }

    Task<HttpResponseMessage> LendCopyAsync(CopyId copyId, MemberId memberId, int days = 14)
    {
        var request = new LendCopyRequest(memberId, days);
        return _client.PutAsJsonAsync($"/library-loans/copies/{copyId.Value}/loan", request, JsonOptions, TestContext.Current.CancellationToken);
    }

    async Task<HttpResponseMessage> ReturnCopyAsync(CopyId copyId, MemberId memberId)
    {
        var request = new ReturnCopyRequest(memberId);
        using var message = new HttpRequestMessage(HttpMethod.Delete, $"/library-loans/copies/{copyId.Value}/loan")
        {
            Content = JsonContent.Create(request, options: JsonOptions)
        };
        return await _client.SendAsync(message, TestContext.Current.CancellationToken);
    }

    Task<HttpResponseMessage> RenewLoanAsync(CopyId copyId, int days = 7)
    {
        var request = new RenewLoanRequest(days);
        return _client.PatchAsJsonAsync($"/library-loans/copies/{copyId.Value}/loan", request, JsonOptions, TestContext.Current.CancellationToken);
    }

    async Task<CopyView> GetCopyAsync(CopyId copyId)
    {
        var response = await _client.GetAsync(new Uri($"/library-loans/copies/{copyId.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var copy = await response.Content.ReadFromJsonAsync<CopyView>(JsonOptions, TestContext.Current.CancellationToken);
        return copy!;
    }

    async Task<MemberView> GetMemberAsync(MemberId memberId)
    {
        var response = await _client.GetAsync(new Uri($"/library-loans/members/{memberId.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var member = await response.Content.ReadFromJsonAsync<MemberView>(JsonOptions, TestContext.Current.CancellationToken);
        return member!;
    }

    async Task<BookView> GetBookAsync(BookId bookId)
    {
        var response = await _client.GetAsync(new Uri($"/library-loans/books/{bookId.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        var book = await response.Content.ReadFromJsonAsync<BookView>(JsonOptions, TestContext.Current.CancellationToken);
        return book!;
    }

    async Task SetMemberSuspensionAsync(MemberId memberId, bool isSuspended)
    {
        var request = new IsSuspendRequest(isSuspended);
        var response = await _client.PutAsJsonAsync($"/library-loans/members/{memberId.Value}/suspension", request, JsonOptions, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    async Task ReserveBookAsync(BookId bookId, MemberId memberId)
    {
        var response = await _client.PutAsync(new Uri($"/library-loans/books/{bookId.Value}/reservations/{memberId.Value}", UriKind.Relative), null, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    async Task CancelReservationAsync(BookId bookId, MemberId memberId)
    {
        var response = await _client.DeleteAsync(new Uri($"/library-loans/books/{bookId.Value}/reservations/{memberId.Value}", UriKind.Relative), TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
    }

    #endregion
}
