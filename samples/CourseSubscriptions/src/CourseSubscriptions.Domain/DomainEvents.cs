using Filin;

namespace CourseSubscriptions;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("CourseDefined")]
        public sealed record CourseDefined(
            [EventTag("course")] string CourseId,
            int Capacity);

        [EventType("CourseCapacityChanged")]
        public sealed record CourseCapacityChanged(
            [EventTag("course")] string CourseId,
            int NewCapacity);

        [EventType("StudentSubscribedToCourse")]
        public sealed record StudentSubscribedToCourse(
            [EventTag("student")] string StudentId,
            [EventTag("course")] string CourseId);
    }
}
