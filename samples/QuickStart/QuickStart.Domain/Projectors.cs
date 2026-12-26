using Filin;

using V1 = QuickStart.DomainEvents.V1;

namespace QuickStart;

// <snippet:create-course-projector>
[Projector("CreateCourseProjector", InMemoryOnly = true)]
[QueryEventTypes(1, "CourseCreated")]
[QueryTagParameters(1, "course")]
[QueryEventTypes(2, "CourseCreated")]
[QueryTagParameters(2, "course_name")]
sealed partial class CreateCourseProjector : IProjector<CourseNameState>
{
    public static CourseNameState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Create(evt),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static CourseNameState Project(DcbEventSequenced domainEvent, CourseNameState state) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Update(state, evt),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static CourseNameState Create(V1.CourseCreated evt) => new()
    {
        CourseId = evt.CourseId,
        CourseName = evt.Name,
        ExistingNames = [evt.Name]
    };

    static CourseNameState Update(CourseNameState state, V1.CourseCreated evt) => state with
    {
        CourseId = evt.CourseId == state.CourseId ? state.CourseId : state.CourseId,
        CourseName = state.CourseName ?? evt.Name,
        ExistingNames = state.ExistingNames.Add(evt.Name)
    };
}
// </snippet:create-course-projector>

// <snippet:register-student-projector>
[Projector("RegisterStudentProjector", InMemoryOnly = true)]
[QueryEventTypes("StudentRegistered")]
[QueryTagParameters("student")]
sealed partial class RegisterStudentProjector : IProjector<StudentRegistrationState>
{
    public static StudentRegistrationState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => new StudentRegistrationState
            {
                StudentId = evt.StudentId,
                Name = evt.Name
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static StudentRegistrationState Project(DcbEventSequenced domainEvent, StudentRegistrationState state) =>
        domainEvent.Event.Payload switch
        {
            V1.StudentRegistered evt => state with
            {
                StudentId = evt.StudentId,
                Name = state.Name ?? evt.Name
            },
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };
}
// </snippet:register-student-projector>

// <snippet:subscribe-projector>
[Projector("SubscribeStudentToCourseProjector")]
[QueryEventTypes(1, "CourseCreated", "StudentSubscribed")]
[QueryEventTypes(2, "StudentRegistered", "StudentSubscribed")]
[QueryTagParameters(1, "course")]
[QueryTagParameters(2, "student")]
sealed partial class SubscribeStudentToCourseProjector : IProjector<StudentCourseSubscriptionState>
{
    public static StudentCourseSubscriptionState Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Create(evt),
            V1.StudentRegistered evt => Create(evt),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static StudentCourseSubscriptionState Project(
        DcbEventSequenced domainEvent,
        StudentCourseSubscriptionState state) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => state with { CourseId = evt.CourseId },
            V1.StudentRegistered evt => state with { StudentId = evt.StudentId },
            V1.StudentSubscribed evt => Update(state, evt),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static StudentCourseSubscriptionState Create(V1.CourseCreated evt) => new()
    {
        StudentId = default,
        CourseId = evt.CourseId
    };

    static StudentCourseSubscriptionState Create(V1.StudentRegistered evt) => new()
    {
        StudentId = evt.StudentId,
        CourseId = default
    };

    static StudentCourseSubscriptionState Update(
        StudentCourseSubscriptionState state,
        V1.StudentSubscribed evt) => state with
        {
            SubscribedCourseIds = state.SubscribedCourseIds.Add(evt.CourseId)
        };
}
// </snippet:subscribe-projector>

// <snippet:active-courses-projector>
[Projector("ActiveCoursesProjector")]
[QueryEventTypes("CourseCreated")]
sealed partial class ActiveCoursesProjector : IProjector<ActiveCourses>
{
    public static ActiveCourses Project(DcbEventSequenced domainEvent) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Add(evt.CourseId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    public static ActiveCourses Project(DcbEventSequenced domainEvent, ActiveCourses state) =>
        domainEvent.Event.Payload switch
        {
            V1.CourseCreated evt => Upsert(state, evt.CourseId, evt.Name),
            var evt => throw new UnexpectedEventTypeException(evt?.GetType())
        };

    static ActiveCourses Add(Guid courseId, string name) => new()
    {
        Courses = System.Collections.Immutable.ImmutableDictionary<Guid, string>.Empty.Add(courseId, name)
    };

    static ActiveCourses Upsert(ActiveCourses state, Guid courseId, string courseName) =>
        state with { Courses = state.Courses.SetItem(courseId, courseName) };
}
// </snippet:active-courses-projector>
