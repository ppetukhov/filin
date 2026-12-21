using Filin;

namespace QuickStart;

// <snippet:create-course-command>
public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("course_name")] string Name) : ICommand<CourseNameState>;
// </snippet:create-course-command>

// <snippet:register-student-command>
public sealed partial record RegisterStudent(
    [EventTag("student")] Guid StudentId,
    string Name) : ICommand<StudentRegistrationState>;
// </snippet:register-student-command>

// <snippet:subscribe-command>
public sealed partial record SubscribeStudentToCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("student")] Guid StudentId) : ICommand<StudentCourseSubscriptionState>;
// </snippet:subscribe-command>

// <snippet:query>
public sealed record GetActiveCourses : IQuery<ActiveCourses>
{
    public Tags GetTags() => [];
}
// </snippet:query>
