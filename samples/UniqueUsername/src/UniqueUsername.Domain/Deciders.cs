using Filin;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername;

[Decider]
sealed class RegisterAccountDecider : IDecider<RegisterAccount, UsernameState>
{
    public static DecideResult Decide(RegisterAccount command) =>
        ToEvent(command, new UsernameKnowledge());

    public static DecideResult Decide(RegisterAccount command, UsernameState state) =>
        ToEvent(command, state.Knowledge);

    static DecideResult ToEvent(RegisterAccount command, UsernameKnowledge knowledge)
    {
        if (knowledge.IsTaken(command.Username))
        {
            return DomainErrors.Username.AlreadyTaken(command.Username);
        }

        if (knowledge.RetainedUntil(command.Username) is { } retainedUntil && retainedUntil > command.Now)
        {
            return DomainErrors.Username.AlreadyTaken(command.Username);
        }

        return new V1.AccountRegistered(command.Username).ToDcbEvent(command);
    }
}

[Decider]
sealed class CloseAccountDecider : IDecider<CloseAccount, UsernameState>
{
    public static DecideResult Decide(CloseAccount command) =>
        DomainErrors.Username.NotInUse(command.Username);

    public static DecideResult Decide(CloseAccount command, UsernameState state) =>
        state.Knowledge.IsTaken(command.Username)
            ? new V1.AccountClosed(command.Username, command.Now).ToDcbEvent(command)
            : DomainErrors.Username.NotInUse(command.Username);
}

[Decider]
sealed class ChangeUsernameDecider : IDecider<ChangeUsername, UsernameChangeState>
{
    public static DecideResult Decide(ChangeUsername command) =>
        DomainErrors.Username.NotInUse(command.Username);

    public static DecideResult Decide(ChangeUsername command, UsernameChangeState state)
    {
        var knowledge = state.Knowledge;

        if (!knowledge.IsTaken(command.Username))
        {
            return DomainErrors.Username.NotInUse(command.Username);
        }

        if (knowledge.IsTaken(command.NewUsername))
        {
            return DomainErrors.Username.AlreadyTaken(command.NewUsername);
        }

        if (knowledge.RetainedUntil(command.NewUsername) is { } retainedUntil && retainedUntil > command.Now)
        {
            return DomainErrors.Username.AlreadyTaken(command.NewUsername);
        }

        return new V1.UsernameChanged(command.Username, command.NewUsername, command.Now).ToDcbEvent([]);
    }
}
