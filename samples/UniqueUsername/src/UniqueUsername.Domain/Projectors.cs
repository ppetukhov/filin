using Filin;

using static UniqueUsername.DomainEvents;

namespace UniqueUsername;

static class UsernameProjection
{
    internal static UsernameKnowledge Apply(UsernameKnowledge knowledge, object? payload) =>
        payload switch
        {
            V1.AccountRegistered evt => knowledge with
            {
                Taken = knowledge.Taken.SetItem(evt.Username, true)
            },
            V1.AccountClosed evt => knowledge with
            {
                Taken = knowledge.Taken.SetItem(evt.Username, false),
                ReleasedAt = knowledge.ReleasedAt.SetItem(evt.Username, evt.ClosedAt)
            },
            V1.UsernameChanged evt => knowledge with
            {
                Taken = knowledge.Taken
                    .SetItem(evt.OldUsername, false)
                    .SetItem(evt.NewUsername, true),
                ReleasedAt = knowledge.ReleasedAt.SetItem(evt.OldUsername, evt.ChangedAt)
            },
            _ => throw new InvalidOperationException($"Unexpected event type {payload?.GetType().Name}.")
        };
}

[Projector("UsernameStateProjector", InMemoryOnly = true)]
[QueryEventTypes("AccountRegistered", "AccountClosed", "UsernameChanged")]
[QueryTagParameters("username")]
sealed partial class UsernameStateProjector : IProjector<UsernameState>
{
    public static UsernameState Project(DcbEventSequenced domainEvent) =>
        Apply(new UsernameState(), domainEvent);

    public static UsernameState Project(DcbEventSequenced domainEvent, UsernameState state) =>
        Apply(state, domainEvent);

    static UsernameState Apply(UsernameState state, DcbEventSequenced domainEvent) =>
        state with { Knowledge = UsernameProjection.Apply(state.Knowledge, domainEvent.Event.Payload) };
}

[Projector("UsernameChangeStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "AccountRegistered", "AccountClosed", "UsernameChanged")]
[QueryTagParameters(1, "username")]
[QueryEventTypes(2, "AccountRegistered", "AccountClosed", "UsernameChanged")]
[QueryTagParameters(2, "username", From = "new-username")]
sealed partial class UsernameChangeStateProjector : IProjector<UsernameChangeState>
{
    public static UsernameChangeState Project(DcbEventSequenced domainEvent) =>
        Apply(new UsernameChangeState(), domainEvent);

    public static UsernameChangeState Project(DcbEventSequenced domainEvent, UsernameChangeState state) =>
        Apply(state, domainEvent);

    static UsernameChangeState Apply(UsernameChangeState state, DcbEventSequenced domainEvent) =>
        state with { Knowledge = UsernameProjection.Apply(state.Knowledge, domainEvent.Event.Payload) };
}
