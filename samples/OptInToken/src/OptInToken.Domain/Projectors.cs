using Filin;

using static OptInToken.DomainEvents;

namespace OptInToken;

[Projector("OptInStateProjector", InMemoryOnly = true)]
[QueryEventTypes("SignUpInitiated", "SignUpConfirmed")]
[QueryTagParameters("emailAddress", "otp")]
sealed partial class OptInStateProjector : IProjector<OptInState>
{
    public static OptInState Project(DcbEventSequenced domainEvent) =>
        Apply(new OptInState(), domainEvent);

    public static OptInState Project(DcbEventSequenced domainEvent, OptInState state) =>
        Apply(state, domainEvent);

    static OptInState Apply(OptInState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.SignUpInitiated evt => state with
            {
                SignUps = state.SignUps.SetItem(
                    (evt.EmailAddress, evt.Otp),
                    new OptInRecord(true, false, evt.Name, evt.ExpiresAt))
            },
            V1.SignUpConfirmed evt => state with
            {
                SignUps = state.SignUps.SetItem(
                    (evt.EmailAddress, evt.Otp),
                    state.SignUps.TryGetValue((evt.EmailAddress, evt.Otp), out var record)
                        ? record with { IsUsed = true }
                        : new OptInRecord(true, true, evt.Name, DateTimeOffset.MinValue))
            },
            var evt => throw new InvalidOperationException($"Unexpected event type {evt?.GetType().Name}.")
        };
}
