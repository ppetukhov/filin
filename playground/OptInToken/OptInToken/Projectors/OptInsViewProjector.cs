using System.Collections.Immutable;

using Filin;

using OptInToken.Exceptions;
using OptInToken.ReadModels;

using static OptInToken.DomainEvents;

namespace OptInToken.Projectors;

[ProjectorId("OptInsViewProjector")]
[QueryEventTypes("SignUpInitiated", "SignUpConfirmed")]
sealed partial class OptInsViewProjector : IProjector<OptInsView>
{
    public static OptInsView Project(DcbEventSequenced domainEvent) => Apply(new OptInsView(), domainEvent);

    public static OptInsView Project(OptInsView state, DcbEventSequenced domainEvent) => Apply(state, domainEvent);

    static OptInsView Apply(OptInsView state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.SignUpInitiated evt => state with
            {
                OptIns = Upsert(state.OptIns, evt.EmailAddress, evt.Otp, item => item with
                {
                    Name = evt.Name,
                    InitiatedAt = evt.InitiatedAt,
                    ExpiresAt = evt.ExpiresAt,
                    IsConfirmed = false
                })
            },
            V1.SignUpConfirmed evt => state with
            {
                OptIns = Update(state.OptIns, evt.EmailAddress, evt.Otp, item => item with
                {
                    IsConfirmed = true,
                    ConfirmedAt = evt.ConfirmedAt
                })
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ImmutableArray<OptInView> Upsert(
        ImmutableArray<OptInView> list,
        EmailAddress email,
        Otp otp,
        Func<OptInView, OptInView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.EmailAddress == email && item.Otp == otp)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list.Add(update(new OptInView { EmailAddress = email, Otp = otp }));
    }

    static ImmutableArray<OptInView> Update(
        ImmutableArray<OptInView> list,
        EmailAddress email,
        Otp otp,
        Func<OptInView, OptInView> update)
    {
        var idx = -1;
        foreach (var item in list)
        {
            idx++;
            if (item.EmailAddress == email && item.Otp == otp)
            {
                return list.SetItem(idx, update(item));
            }
        }
        return list;
    }
}
