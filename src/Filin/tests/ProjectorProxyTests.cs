using Filin.Internal;

namespace Filin.Tests;

public class ProjectorProxyTests
{
    [Fact]
    public void Proxy_Properties_ShouldReturnTargetProjectorMetadata()
    {
        // Arrange
#pragma warning disable CA1859 // Use concrete types when possible for improved performance
        IProjectorProxy<StudentCourseSubscriptionState> proxy =
            new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
#pragma warning restore CA1859 // Use concrete types when possible for improved performance

        // Act & Assert
        Assert.Equal("SubscribeStudentToCourseProjector", proxy.ProjectorId.Value);
        Assert.Equal(SubscribeStudentToCourseProjector.InMemoryOnly, proxy.InMemoryOnly);
        Assert.False(proxy.InMemoryOnly);
    }

    [Fact]
    public void Proxy_QueryAndProjectionId_ShouldDelegateToProjector()
    {
        var proxy = new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
        Tags tags = [new Tag("course:11111111-1111-1111-1111-111111111111"), new Tag("student:22222222-2222-2222-2222-222222222222")];

        var query = proxy.GetQuery(tags);
        var projectionId = proxy.GetProjectionId(tags);

        Assert.NotEqual(default, query);
        Assert.Equal(SubscribeStudentToCourseProjector.ProjectorId, projectionId.ProjectorId);
        Assert.Equal(SubscribeStudentToCourseProjector.GetProjectionId(tags), projectionId);
    }

    [Fact]
    public void Proxy_Project_ShouldDelegateBothOverloads()
    {
        var proxy = new ProjectorProxy<SubscribeStudentToCourseProjector, StudentCourseSubscriptionState>();
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseEvent = CreateSequencedEvent(new DomainEvents.V1.CourseCreated(courseId, "Course"));
        var registrationEvent = CreateSequencedEvent(new DomainEvents.V1.StudentRegistered(studentId, "Student"));

        var initial = proxy.Project(courseEvent);
        var updated = proxy.Project(initial, registrationEvent);

        Assert.Equal(courseId, initial.CourseId);
        Assert.Equal(Guid.Empty, initial.StudentId);
        Assert.Equal(studentId, updated.StudentId);
    }

    static DcbEventSequenced CreateSequencedEvent(object payload) =>
        new(new EventPosition(1), DateTimeOffset.UtcNow, new DcbEvent
        {
            EventType = "Event",
            Payload = payload
        });
}
