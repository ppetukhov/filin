using Filin.Internal;

namespace Filin.Tests;

public class DeciderProxyTests
{
    [Fact]
    public void Proxy_Decide_WithoutState_ShouldInvokeStaticDeciderMethod()
    {
        // Arrange
#pragma warning disable CA1859 // Use concrete types when possible for improved performance
        IDeciderProxy<SubscribeStudentToCourse, StudentCourseSubscriptionState> proxy =
            new DeciderProxy<SubscribeStudentToCourseDecider, SubscribeStudentToCourse, StudentCourseSubscriptionState>();
#pragma warning restore CA1859 // Use concrete types when possible for improved performance

        var command = new SubscribeStudentToCourse(Guid.NewGuid(), Guid.NewGuid());

        // Act
        var result = proxy.Decide(command);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("COURSE_NOT_FOUND", result.Error.Code);
    }

    [Fact]
    public void Proxy_Decide_WithState_ShouldInvokeStaticDeciderMethod()
    {
        var proxy = new DeciderProxy<SubscribeStudentToCourseDecider, SubscribeStudentToCourse, StudentCourseSubscriptionState>();
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var command = new SubscribeStudentToCourse(courseId, studentId);
        var state = new StudentCourseSubscriptionState
        {
            CourseId = courseId,
            StudentId = studentId
        };

        var result = proxy.Decide(command, state);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Count);
    }
}
