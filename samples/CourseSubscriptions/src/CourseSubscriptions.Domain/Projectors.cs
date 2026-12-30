using System.Collections.Immutable;

using Filin;

using static CourseSubscriptions.DomainEvents;

namespace CourseSubscriptions;

[Projector("CourseStateProjector", InMemoryOnly = true)]
[QueryEventTypes("CourseDefined", "CourseCapacityChanged")]
[QueryTagParameters("course")]
sealed partial class CourseStateProjector : IProjector<CourseState>
{
    public static CourseState Project(DcbEventSequenced domainEvent) =>
        Apply(new CourseState(), domainEvent);

    public static CourseState Project(DcbEventSequenced domainEvent, CourseState state) =>
        Apply(state, domainEvent);

    static CourseState Apply(CourseState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseDefined evt => state with
            {
                ExistingCourses = state.ExistingCourses.Add(evt.CourseId),
                Capacities = state.Capacities.SetItem(evt.CourseId, evt.Capacity)
            },
            V1.CourseCapacityChanged evt => state with
            {
                Capacities = state.Capacities.SetItem(evt.CourseId, evt.NewCapacity)
            },
            var evt => throw Unexpected(evt)
        };

    internal static InvalidOperationException Unexpected(object? payload) =>
        new($"Unexpected event type {payload?.GetType().Name}.");
}

[Projector("SubscribeCourseStateProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "CourseDefined", "CourseCapacityChanged", "StudentSubscribedToCourse")]
[QueryTagParameters(1, "course")]
[QueryEventTypes(2, "StudentSubscribedToCourse")]
[QueryTagParameters(2, "student")]
sealed partial class SubscribeCourseStateProjector : IProjector<SubscribeCourseState>
{
    public static SubscribeCourseState Project(DcbEventSequenced domainEvent) =>
        Apply(new SubscribeCourseState(), domainEvent);

    public static SubscribeCourseState Project(DcbEventSequenced domainEvent, SubscribeCourseState state) =>
        Apply(state, domainEvent);

    static SubscribeCourseState Apply(SubscribeCourseState state, DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseDefined evt => state with
            {
                ExistingCourses = state.ExistingCourses.Add(evt.CourseId),
                Capacities = state.Capacities.SetItem(evt.CourseId, evt.Capacity)
            },
            V1.CourseCapacityChanged evt => state with
            {
                Capacities = state.Capacities.SetItem(evt.CourseId, evt.NewCapacity)
            },
            V1.StudentSubscribedToCourse evt => state with
            {
                Subscriptions = state.Subscriptions.Add((evt.StudentId, evt.CourseId)),
                CourseSubscriptionCounts = Increment(state.CourseSubscriptionCounts, evt.CourseId),
                StudentSubscriptionCounts = Increment(state.StudentSubscriptionCounts, evt.StudentId)
            },
            var evt => throw CourseStateProjector.Unexpected(evt)
        };

    static ImmutableDictionary<string, int> Increment(ImmutableDictionary<string, int> counts, string id) =>
        counts.SetItem(id, counts.GetValueOrDefault(id) + 1);
}
