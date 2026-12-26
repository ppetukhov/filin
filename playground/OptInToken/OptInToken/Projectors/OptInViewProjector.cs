using Filin;

using OptInToken.Exceptions;
using OptInToken.ReadModels;

using static OptInToken.DomainEvents;

namespace OptInToken.Projectors;

[Projector("OptInViewProjector", InMemoryOnly = true)]
[QueryEventTypes("SignUpInitiated", "SignUpConfirmed")]
[QueryTagParameters("emailAddress", "otp")]
sealed partial class OptInViewProjector : IProjector<OptInView>
{
    public static OptInView Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.SignUpInitiated evt => new OptInView
            {
                EmailAddress = evt.EmailAddress,
                Otp = evt.Otp,
                Name = evt.Name,
                IsConfirmed = false,
                InitiatedAt = evt.InitiatedAt,
                ExpiresAt = evt.ExpiresAt
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static OptInView Project(DcbEventSequenced domainEvent, OptInView state) =>
        domainEvent.Event.Payload switch
        {
            V1.SignUpConfirmed evt => state with
            {
                IsConfirmed = true,
                ConfirmedAt = evt.ConfirmedAt
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
