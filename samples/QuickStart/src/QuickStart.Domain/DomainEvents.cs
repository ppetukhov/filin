// <snippet:events>
using Filin;

namespace QuickStart;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("CourseCreated")]
        public sealed record CourseCreated(
            [EventTag("course")] Guid CourseId,
            [EventTag("course_name")] string Name);

        [EventType("StudentRegistered")]
        public sealed record StudentRegistered(
            [EventTag("student")] Guid StudentId,
            string Name);

        [EventType("StudentSubscribed")]
        public sealed record StudentSubscribed(
            [EventTag("course")] Guid CourseId,
            [EventTag("student")] Guid StudentId);
    }
}
// </snippet:events>
