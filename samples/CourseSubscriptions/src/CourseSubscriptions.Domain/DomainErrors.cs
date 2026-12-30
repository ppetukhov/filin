using Filin;

namespace CourseSubscriptions;

static class DomainErrors
{
    internal static class Course
    {
        internal static DecideResult AlreadyExists(string courseId) =>
            ("COURSE_ALREADY_EXISTS", $"Course '{courseId}' already exists.");

        internal static DecideResult NotFound(string courseId) =>
            ("COURSE_NOT_FOUND", $"Course '{courseId}' does not exist.");

        internal static DecideResult CapacityUnchanged(string courseId) =>
            ("COURSE_CAPACITY_UNCHANGED", $"Capacity of course '{courseId}' is unchanged.");

        internal static DecideResult Full(string courseId) =>
            ("COURSE_FULL", $"Course '{courseId}' is full.");
    }

    internal static class Student
    {
        internal static DecideResult AlreadySubscribed(string studentId, string courseId) =>
            ("STUDENT_ALREADY_SUBSCRIBED", $"Student '{studentId}' is already subscribed to course '{courseId}'.");

        internal static DecideResult TooManySubscriptions(string studentId) =>
            ("STUDENT_TOO_MANY_SUBSCRIPTIONS", $"Student '{studentId}' is subscribed to too many courses.");
    }
}
