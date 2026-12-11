namespace LibraryLoans.ReadModels;

/// <summary>
/// State record tracking member suspension status.
/// </summary>
public sealed record MemberStatusState
{
    /// <summary>Gets a value indicating whether the member is currently suspended.</summary>
    public bool IsSuspended { get; init; }
}
