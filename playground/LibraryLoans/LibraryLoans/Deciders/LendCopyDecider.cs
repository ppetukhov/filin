using Filin;

using LibraryLoans.ReadModels;

using static LibraryLoans.DomainEvents;

namespace LibraryLoans.Deciders;

[Decider]
sealed class LendCopyDecider : IDecider<LendCopy, LendCopyState>
{
    /// <summary>Maximum allowed concurrent loans per member.</summary>
    public const int MaxConcurrentLoans = 3;

    public static DecideResult Decide(LendCopy command) =>
        DomainErrors.Copy.NotExists(command.CopyId);

    public static DecideResult Decide(LendCopy command, LendCopyState state)
    {
        if (!state.Exists)
        {
            return DomainErrors.Copy.NotExists(command.CopyId);
        }

        if (state.IsLent)
        {
            return DomainErrors.Copy.AlreadyLent(command.CopyId);
        }

        if (state.MemberActiveLoansCount.TryGetValue(command.MemberId, out var cnt) && cnt >= MaxConcurrentLoans)
        {
            return DomainErrors.Member.TooManyLoans(command.MemberId);
        }

        if (state.IsBorrowerSuspended)
        {
            return DomainErrors.Member.IsSuspended(command.MemberId);
        }

        return new V1.CopyLent(command.CopyId, command.MemberId, command.DueDate).ToDcbEvent(command);
    }
}
