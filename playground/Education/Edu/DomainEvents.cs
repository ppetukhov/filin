using Filin;

namespace Edu;

static partial class DomainEvents
{
    internal static partial class V1
    {
        [EventType("CourseCreated")]
        public sealed record CourseCreated([EventTag("course")] CourseId CourseId, [EventTag("course_name")] string Name);

        [EventType("CourseRenamed")]
        public sealed record CourseRenamed([EventTag("course")] CourseId CourseId, [EventTag("course_name")] string NewName, string OldName) { }

        [EventType("CourseCapacityChanged")]
        public sealed record CourseCapacityChanged([EventTag("course")] CourseId CourseId, uint Capacity);

        [EventType("StudentRegistered")]
        public sealed record StudentRegistered(string Name)
        {
            [EventTag("student")]
            public StudentId StudentId { get; init; }
        }

        [EventType("StudentSubscribed")]
        public sealed record StudentSubscribed(
            [EventTag("course")] CourseId CourseId,
            [EventTag("student")] StudentId StudentId);

        [EventType("StudentUnsubscribed")]
        public sealed record StudentUnsubscribed(
            [EventTag("course")] CourseId CourseId,
            [EventTag("student")] StudentId StudentId);
    }
}

