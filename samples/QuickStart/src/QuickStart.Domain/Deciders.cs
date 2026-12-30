using Filin;

using V1 = QuickStart.DomainEvents.V1;

namespace QuickStart;

[Decider]
sealed class CreateCourseDecider : IDecider<CreateCourse, CourseNameState>
{
    public static DecideResult Decide(CreateCourse command) =>
        new V1.CourseCreated(command.CourseId, command.Name).ToDcbEvent(command.GetTags());

    public static DecideResult Decide(CreateCourse command, CourseNameState state)
    {
        if (state.CourseId == command.CourseId)
        {
            return DomainErrors.Course.AlreadyExists(command.CourseId);
        }

        if (state.ExistingNames.Contains(command.Name))
        {
            return DomainErrors.Course.DuplicateName(command.Name);
        }

        return new V1.CourseCreated(command.CourseId, command.Name).ToDcbEvent(command.GetTags());
    }
}

[Decider]
sealed class RegisterStudentDecider : IDecider<RegisterStudent, StudentRegistrationState>
{
    public static DecideResult Decide(RegisterStudent command) =>
        new V1.StudentRegistered(command.StudentId, command.Name).ToDcbEvent(command.GetTags());

    public static DecideResult Decide(RegisterStudent command, StudentRegistrationState state) =>
        DomainErrors.Student.AlreadyRegistered(command.StudentId);
}

// <snippet:decider>
[Decider]
sealed class SubscribeStudentToCourseDecider : IDecider<SubscribeStudentToCourse, StudentCourseSubscriptionState>
{
    public static DecideResult Decide(SubscribeStudentToCourse command) =>
        DomainErrors.Course.NotFound(command.CourseId);

    public static DecideResult Decide(
        SubscribeStudentToCourse command,
        StudentCourseSubscriptionState state)
    {
        if (state.StudentId == default)
        {
            return DomainErrors.Student.NotFound(command.StudentId);
        }

        if (state.CourseId == default)
        {
            return DomainErrors.Course.NotFound(command.CourseId);
        }

        if (state.SubscribedCourseIds.Contains(command.CourseId))
        {
            return DomainErrors.Student.AlreadySubscribed(command.StudentId, command.CourseId);
        }

        return new V1.StudentSubscribed(
                CourseId: command.CourseId,
                StudentId: command.StudentId)
            .ToDcbEvent(command.GetTags());
    }
}
// </snippet:decider>

// <snippet:domain-errors>
static class DomainErrors
{
    internal static class Student
    {
        internal static DecideResult NotFound(Guid studentId) =>
            ("STUDENT_NOT_FOUND", $"Student with ID '{studentId}' was not found.");

        internal static DecideResult AlreadyRegistered(Guid studentId) =>
            ("STUDENT_ALREADY_REGISTERED", $"Student with ID '{studentId}' is already registered.");

        internal static DecideResult AlreadySubscribed(Guid studentId, Guid courseId) =>
            ("STUDENT_ALREADY_SUBSCRIBED", $"Student with ID '{studentId}' is already subscribed to course with ID '{courseId}'.");
    }

    internal static class Course
    {
        internal static DecideResult NotFound(Guid courseId) =>
            ("COURSE_NOT_FOUND", $"Course with ID '{courseId}' was not found.");

        internal static DecideResult AlreadyExists(Guid courseId) =>
            ("COURSE_ALREADY_EXISTS", $"Course with ID '{courseId}' already exists.");

        internal static DecideResult DuplicateName(string name) =>
            ("COURSE_DUPLICATE_NAME", $"Course with name '{name}' already exists.");
    }
}
// </snippet:domain-errors>
