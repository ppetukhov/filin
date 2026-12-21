using Filin;

using V1 = QuickStart.DomainEvents.V1;

namespace QuickStart.Tests;

public sealed class DomainTests
{
    [Fact]
    public void SubscribeDecider_ReturnsEvent_WhenInvariantsHold()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var state = new StudentCourseSubscriptionState
        {
            StudentId = studentId,
            CourseId = courseId
        };

        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse(courseId, studentId),
            state);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Count);
        Assert.Equal("StudentSubscribed", result[0].EventType.Value);
    }

    [Fact]
    public void SubscribeDecider_ReturnsError_WhenAlreadySubscribed()
    {
        var studentId = Guid.NewGuid();
        var courseId = Guid.NewGuid();
        var state = new StudentCourseSubscriptionState
        {
            StudentId = studentId,
            CourseId = courseId,
            SubscribedCourseIds = [courseId]
        };

        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse(courseId, studentId),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("STUDENT_ALREADY_SUBSCRIBED", result.Error.Code);
    }

    [Fact]
    public void SubscribeProjector_HydratesStateFromEvents()
    {
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var courseState = SubscribeStudentToCourseProjector.Project(CreateSequenced(
            new V1.CourseCreated(courseId, "C#")));

        var studentState = SubscribeStudentToCourseProjector.Project(
            CreateSequenced(new V1.StudentRegistered(studentId, "Alice")),
            courseState);

        var subscribedState = SubscribeStudentToCourseProjector.Project(
            CreateSequenced(new V1.StudentSubscribed(courseId, studentId)),
            studentState);

        Assert.Equal(courseId, subscribedState.CourseId);
        Assert.Equal(studentId, subscribedState.StudentId);
        Assert.Contains(courseId, subscribedState.SubscribedCourseIds);
    }

    [Fact]
    public void CreateCourseDecider_RejectsDuplicateName()
    {
        var state = new CourseNameState
        {
            ExistingNames = ["C#"]
        };

        var result = CreateCourseDecider.Decide(
            new CreateCourse(Guid.NewGuid(), "C#"),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("COURSE_DUPLICATE_NAME", result.Error.Code);
    }

    [Fact]
    public void ActiveCoursesProjector_ProjectsCourseCreated()
    {
        var courseId = Guid.NewGuid();
        var state = ActiveCoursesProjector.Project(CreateSequenced(new V1.CourseCreated(courseId, "C#")));

        Assert.Equal("C#", state.Courses[courseId]);
    }

    static DcbEventSequenced CreateSequenced(object payload) => new(
        new EventPosition(1),
        DateTimeOffset.UtcNow,
        new DcbEvent
        {
            EventType = new EventType(payload.GetType().Name),
            Payload = payload
        });
}
