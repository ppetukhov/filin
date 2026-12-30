using System.Collections.Immutable;

namespace LibraryLoans;

public sealed record CatalogState
{
    public ImmutableHashSet<string> Copies { get; init; } = [];
}

public sealed record LendingState
{
    public ImmutableHashSet<string> CopiesInCatalog { get; init; } = [];

    public ImmutableDictionary<string, string> BorrowerByCopy { get; init; } = [];

    public ImmutableDictionary<string, int> LoanCounts { get; init; } = [];
}

public sealed record CopyLoanState
{
    public string? BookId { get; init; }

    public string? BorrowerId { get; init; }

    public int RenewalCount { get; init; }
}

public sealed record MemberStatusState
{
    public bool IsSuspended { get; init; }
}

public sealed record BookReservationsState
{
    public ImmutableHashSet<string> ReservingMemberIds { get; init; } = [];
}

public sealed record RenewLoanState
{
    public CopyLoanState? Copy { get; init; }

    public MemberStatusState? Member { get; init; }

    public BookReservationsState? Book { get; init; }
}
