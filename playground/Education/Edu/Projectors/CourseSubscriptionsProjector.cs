using Edu.Exceptions;
using Edu.ReadModels;

using Filin;

using static Edu.DomainEvents;

namespace Edu.Projectors;

[ProjectorId("CourseSubscriptions")]
[QueryEventTypes("CourseCreated", "StudentSubscribed", "StudentUnsubscribed")]
[QueryTagParameters("course")]
sealed partial class CourseSubscriptionsProjector : IProjector<CourseSubscriptions>
{
    public static CourseSubscriptions Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => new CourseSubscriptions { CourseId = evt.CourseId, Students = [] },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static CourseSubscriptions Project(CourseSubscriptions state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentSubscribed evt when state.CourseId == evt.CourseId => state with { Students = state.Students.Add(evt.StudentId) },
            V1.StudentUnsubscribed evt when state.CourseId == evt.CourseId => state with { Students = state.Students.Remove(evt.StudentId) },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
