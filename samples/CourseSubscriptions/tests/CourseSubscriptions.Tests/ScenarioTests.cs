using Filin;

using static CourseSubscriptions.DomainEvents;

namespace CourseSubscriptions.Tests;

public sealed class ScenarioTests
{
    [Fact]
    public void Define_course_with_existing_id()
    {
        var state = BuildCourseState(new V1.CourseDefined("c1", 10));

        var result = DefineCourseDecider.Decide(new DefineCourse("c1", 15), state);

        Assert.True(result.IsFailure);
        Assert.Equal("COURSE_ALREADY_EXISTS", result.Error.Code);
    }

    [Fact]
    public void Define_course_with_new_id()
    {
        var result = DefineCourseDecider.Decide(new DefineCourse("c1", 15), new CourseState());

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.CourseDefined>(result[0].Payload);
        Assert.Equal(("c1", 15), (evt.CourseId, evt.Capacity));
    }

    [Fact]
    public void Change_capacity_of_non_existing_course()
    {
        var result = ChangeCourseCapacityDecider.Decide(new ChangeCourseCapacity("c0", 15), new CourseState());

        Assert.True(result.IsFailure);
        Assert.Equal("COURSE_NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public void Change_capacity_of_course_to_new_value()
    {
        var state = BuildCourseState(new V1.CourseDefined("c1", 12));

        var result = ChangeCourseCapacityDecider.Decide(new ChangeCourseCapacity("c1", 15), state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.CourseCapacityChanged>(result[0].Payload);
        Assert.Equal(("c1", 15), (evt.CourseId, evt.NewCapacity));
    }

    [Fact]
    public void Subscribe_student_to_non_existing_course()
    {
        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse("s1", "c0"),
            new SubscribeCourseState());

        Assert.True(result.IsFailure);
        Assert.Equal("COURSE_NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public void Subscribe_student_to_fully_booked_course()
    {
        var state = BuildSubscribeState(
            new V1.CourseDefined("c1", 3),
            new V1.StudentSubscribedToCourse("s1", "c1"),
            new V1.StudentSubscribedToCourse("s2", "c1"),
            new V1.StudentSubscribedToCourse("s3", "c1"));

        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse("s4", "c1"),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("COURSE_FULL", result.Error.Code);
    }

    [Fact]
    public void Subscribe_student_to_same_course_twice()
    {
        var state = BuildSubscribeState(
            new V1.CourseDefined("c1", 10),
            new V1.StudentSubscribedToCourse("s1", "c1"));

        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse("s1", "c1"),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("STUDENT_ALREADY_SUBSCRIBED", result.Error.Code);
    }

    [Fact]
    public void Subscribe_student_to_more_than_five_courses()
    {
        var state = BuildSubscribeState(
            new V1.CourseDefined("c6", 10),
            new V1.StudentSubscribedToCourse("s1", "c1"),
            new V1.StudentSubscribedToCourse("s1", "c2"),
            new V1.StudentSubscribedToCourse("s1", "c3"),
            new V1.StudentSubscribedToCourse("s1", "c4"),
            new V1.StudentSubscribedToCourse("s1", "c5"));

        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse("s1", "c6"),
            state);

        Assert.True(result.IsFailure);
        Assert.Equal("STUDENT_TOO_MANY_SUBSCRIPTIONS", result.Error.Code);
    }

    [Fact]
    public void Subscribe_student_to_course_with_capacity()
    {
        var state = BuildSubscribeState(new V1.CourseDefined("c1", 10));

        var result = SubscribeStudentToCourseDecider.Decide(
            new SubscribeStudentToCourse("s1", "c1"),
            state);

        Assert.True(result.IsSuccess);
        var evt = Assert.IsType<V1.StudentSubscribedToCourse>(result[0].Payload);
        Assert.Equal(("s1", "c1"), (evt.StudentId, evt.CourseId));
    }

    static CourseState BuildCourseState(params object[] events)
    {
        var state = new CourseState();

        foreach (var evt in events)
        {
            state = CourseStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
    }

    static SubscribeCourseState BuildSubscribeState(params object[] events)
    {
        var state = new SubscribeCourseState();

        foreach (var evt in events)
        {
            state = SubscribeCourseStateProjector.Project(CreateSequenced(evt), state);
        }

        return state;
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
