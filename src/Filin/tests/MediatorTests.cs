using Filin.DependencyInjection;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests;

public class MediatorTests
{
    [Fact]
    public async Task SendAsync_ValidCommand_ShouldExecuteSuccessfully()
    {
        // Arrange - Setup DI container with Stubs and Filin core services
        using var provider = CreateServiceProvider();
        var mediator = provider.GetRequiredService<IMediator>();

        var command = new SubscribeStudentToCourse(Guid.NewGuid(), Guid.NewGuid());

        // Act & Assert - Command execution should complete cleanly without throwing
        await mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, CancellationToken.None);
    }

    [Fact]
    public async Task QueryAsync_ValidQuery_ShouldReturnExpectedResult()
    {
        // Arrange - Setup container and get mediator
        using var provider = CreateServiceProvider();
        var mediator = provider.GetRequiredService<IMediator>();

        var query = new GetActiveCourses();

        // Act - Execute query through mediator
        var result = await mediator.QueryAsync<GetActiveCourses, ActiveCourses>(query, CancellationToken.None);

        // Assert - Verify that query executes and returns a result (or null if uninitialized)
        Assert.Null(result);
    }

    [Fact]
    public async Task SendAsync_NullCommand_ShouldThrowArgumentNullException()
    {
        // Arrange
        using var provider = CreateServiceProvider();
        var mediator = provider.GetRequiredService<IMediator>();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(null!, CancellationToken.None));
    }

    [Fact]
    public async Task QueryAsync_NullQuery_ShouldThrowArgumentNullException()
    {
        // Arrange
        using var provider = CreateServiceProvider();
        var mediator = provider.GetRequiredService<IMediator>();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            mediator.QueryAsync<GetActiveCourses, ActiveCourses>(null!, CancellationToken.None));
    }

    [Fact]
    public async Task ExecuteAsync_WithExistingState_ShouldAppendEventAndReturnUpdatedState()
    {
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var eventStore = new StubEventStore(
        [
            CreateSequencedEvent(1, CreateDomainEvent("CourseCreated", new DomainEvents.V1.CourseCreated(courseId, "C#"), new Tag($"course:{courseId}"))),
            CreateSequencedEvent(2, CreateDomainEvent("StudentRegistered", new DomainEvents.V1.StudentRegistered(studentId, "Student"), new Tag($"student:{studentId}")))
        ]);
        var appendBlock = new TestAppendEventsBlock(eventStore);
        using var provider = CreateServiceProvider(eventStore, appendBlock);
        var mediator = provider.GetRequiredService<IMediator>();
        var command = new SubscribeStudentToCourse(courseId, studentId);

        var result = await mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(
            command,
            TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess);
        Assert.Contains(courseId, result.State.SubscribedCourseIds);
        Assert.Equal(1, appendBlock.AttemptCount);
        Assert.Equal(new EventPosition(2), Assert.Single(appendBlock.Conditions).After);
    }

    [Fact]
    public async Task QueryAsync_WithExistingEvents_ShouldReturnProjection()
    {
        var courseId = Guid.NewGuid();
        var eventStore = new StubEventStore(
        [
            CreateSequencedEvent(1, CreateDomainEvent("CourseCreated", new DomainEvents.V1.CourseCreated(courseId, "Event Sourcing"), new Tag($"course:{courseId}")))
        ]);
        using var provider = CreateServiceProvider(eventStore);
        var mediator = provider.GetRequiredService<IMediator>();

        var result = await mediator.QueryAsync<GetActiveCourses, ActiveCourses>(
            new GetActiveCourses(),
            TestContext.Current.CancellationToken);

        Assert.NotNull(result);
        Assert.Equal("Event Sourcing", result.Courses[courseId]);
    }

    static DcbEvent CreateDomainEvent(string eventType, object payload, params Tag[] tags) => new()
    {
        EventType = new EventType(eventType),
        Tags = Tags.Create(tags),
        Payload = payload
    };

    static DcbEventSequenced CreateSequencedEvent(int position, DcbEvent dcbEvent) =>
        new(
            new EventPosition((ulong)position),
            new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
            dcbEvent);

    // Helper method to setup ServiceProvider with clean Stubs and Filin setup
    static ServiceProvider CreateServiceProvider(IEventStore? eventStore = null, IAppendEventsBlock? appendBlock = null)
    {
        var services = new ServiceCollection();

        // Register stubs for EventStore and AppendEventsBlock
        services.AddSingleton(eventStore ?? new StubEventStore());
        services.AddSingleton(appendBlock ?? new StubAppendEventsBlock());
        services.AddSingleton(NullLoggerFactory.Instance);

        // Register Filin framework core
        services.AddFilin();
        services.AddTypeManifestAssembly(typeof(GetActiveCourses).Assembly);

        return services.BuildServiceProvider();
    }
}
