using Filin;

using static CourseSubscriptions.DomainEvents;

namespace CourseSubscriptions;

[Decider]
sealed class DefineCourseDecider : IDecider<DefineCourse, CourseState>
{
    public static DecideResult Decide(DefineCourse command) => ToEvent(command, exists: false);

    public static DecideResult Decide(DefineCourse command, CourseState state) =>
        ToEvent(command, state.ExistingCourses.Contains(command.CourseId));

    static DecideResult ToEvent(DefineCourse command, bool exists) =>
        exists
            ? DomainErrors.Course.AlreadyExists(command.CourseId)
            : new V1.CourseDefined(command.CourseId, command.Capacity).ToDcbEvent(command);
}

[Decider]
sealed class ChangeCourseCapacityDecider : IDecider<ChangeCourseCapacity, CourseState>
{
    public static DecideResult Decide(ChangeCourseCapacity command) =>
        DomainErrors.Course.NotFound(command.CourseId);

    public static DecideResult Decide(ChangeCourseCapacity command, CourseState state)
    {
        if (!state.ExistingCourses.Contains(command.CourseId))
        {
            return DomainErrors.Course.NotFound(command.CourseId);
        }

        if (state.Capacities.GetValueOrDefault(command.CourseId) == command.NewCapacity)
        {
            return DomainErrors.Course.CapacityUnchanged(command.CourseId);
        }

        return new V1.CourseCapacityChanged(command.CourseId, command.NewCapacity).ToDcbEvent(command);
    }
}

[Decider]
sealed class SubscribeStudentToCourseDecider : IDecider<SubscribeStudentToCourse, SubscribeCourseState>
{
    public static DecideResult Decide(SubscribeStudentToCourse command) =>
        DomainErrors.Course.NotFound(command.CourseId);

    public static DecideResult Decide(SubscribeStudentToCourse command, SubscribeCourseState state)
    {
        if (!state.ExistingCourses.Contains(command.CourseId))
        {
            return DomainErrors.Course.NotFound(command.CourseId);
        }

        var capacity = state.Capacities.GetValueOrDefault(command.CourseId);
        var courseCount = state.CourseSubscriptionCounts.GetValueOrDefault(command.CourseId);

        if (courseCount >= capacity)
        {
            return DomainErrors.Course.Full(command.CourseId);
        }

        if (state.Subscriptions.Contains((command.StudentId, command.CourseId)))
        {
            return DomainErrors.Student.AlreadySubscribed(command.StudentId, command.CourseId);
        }

        if (state.StudentSubscriptionCounts.GetValueOrDefault(command.StudentId) >= 5)
        {
            return DomainErrors.Student.TooManySubscriptions(command.StudentId);
        }

        return new V1.StudentSubscribedToCourse(command.StudentId, command.CourseId).ToDcbEvent(command);
    }
}
