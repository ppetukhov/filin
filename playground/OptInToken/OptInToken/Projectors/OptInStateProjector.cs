using Filin;

using OptInToken.Exceptions;
using OptInToken.ReadModels;

using static OptInToken.DomainEvents;

namespace OptInToken.Projectors;

[Projector("OptInStateProjector", InMemoryOnly = true)]
[QueryEventTypes("SignUpInitiated", "SignUpConfirmed")]
[QueryTagParameters("emailAddress", "otp")]
sealed partial class OptInStateProjector : IProjector<OptInState>
{
    public static OptInState Project(DcbEventSequenced domainEvent) => Apply(new OptInState(), domainEvent);

    public static OptInState Project(DcbEventSequenced domainEvent, OptInState state) => Apply(state, domainEvent);

    static OptInState Apply(OptInState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.SignUpInitiated evt => state with
            {
                IsPending = true,
                IsUsed = false,
                Name = evt.Name,
                ExpiresAt = evt.ExpiresAt
            },
            V1.SignUpConfirmed => state with
            {
                IsUsed = true
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
