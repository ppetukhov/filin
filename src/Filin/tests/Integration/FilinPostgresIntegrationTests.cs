using Filin.Storage;

namespace Filin.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class FilinPostgresIntegrationTests(FilinPostgresFixture fixture)
    : IClassFixture<FilinPostgresFixture>
{
    static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ExecuteAndQuery_EndToEnd_ShouldPersistEventsAndProjections()
    {
        await using var host = await FilinIntegrationTestHost.StartAsync(fixture);
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        await SeedCourseAndStudentAsync(host, courseId, studentId);
        var command = new SubscribeStudentToCourse(courseId, studentId);

        var result = await host.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token);

        Assert.True(result.IsSuccess);
        Assert.Contains(courseId, result.State.SubscribedCourseIds);

        var activeCourses = await host.Mediator.QueryAsync<GetActiveCourses, ActiveCourses>(new GetActiveCourses(), Token);

        Assert.NotNull(activeCourses);
        Assert.Equal("Integration Course", activeCourses.Courses[courseId]);

        var events = await ReadAllEventsAsync(host);
        Assert.Equal(3, events.Count);
        Assert.Contains(events, static e => e.Event.Payload is DomainEvents.V1.StudentSubscribed);

        var activeProjection = await WaitForProjectionAsync(host, ActiveCoursesProjector.GetProjectionId(default));
        Assert.IsType<ActiveCourses>(activeProjection.Payload);

        var subscriptionProjection = await WaitForProjectionAsync(
            host,
            SubscribeStudentToCourseProjector.GetProjectionId(command.GetTags()));
        Assert.IsType<StudentCourseSubscriptionState>(subscriptionProjection.Payload);
    }

    [Fact]
    public async Task Execute_BusinessErrors_ShouldReturnFailuresWithoutAppendingEvents()
    {
        await using var host = await FilinIntegrationTestHost.StartAsync(fixture);
        var missingCommand = new SubscribeStudentToCourse(Guid.NewGuid(), Guid.NewGuid());

        var missing = await host.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(missingCommand, Token);

        Assert.True(missing.IsFailure);
        Assert.Equal("COURSE_NOT_FOUND", missing.Error.Code);
        Assert.Empty(await ReadAllEventsAsync(host));

        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        await SeedCourseAndStudentAsync(host, courseId, studentId);
        var command = new SubscribeStudentToCourse(courseId, studentId);
        var success = await host.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token);
        Assert.True(success.IsSuccess);

        var duplicate = await host.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token);

        Assert.True(duplicate.IsFailure);
        Assert.Equal("STUDENT_ALREADY_SUBSCRIBED", duplicate.Error.Code);
        var events = await ReadAllEventsAsync(host);
        Assert.Equal(3, events.Count);
        Assert.Single(events, static e => e.Event.Payload is DomainEvents.V1.StudentSubscribed);
    }

    [Fact]
    public async Task Execute_ConcurrentIdenticalCommands_ShouldAllowSingleSubscription()
    {
        await using var host = await FilinIntegrationTestHost.StartAsync(fixture);
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        await SeedCourseAndStudentAsync(host, courseId, studentId);
        var command = new SubscribeStudentToCourse(courseId, studentId);

        var results = await Task.WhenAll(
            host.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token),
            host.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token));

        Assert.Single(results, static result => result.IsSuccess);
        var failure = Assert.Single(results, static result => result.IsFailure);
        Assert.Equal("STUDENT_ALREADY_SUBSCRIBED", failure.Error.Code);
        var events = await ReadAllEventsAsync(host);
        Assert.Equal(3, events.Count);
        Assert.Single(events, static e => e.Event.Payload is DomainEvents.V1.StudentSubscribed);
    }

    [Fact]
    public async Task ColdHost_ShouldRestoreCommandAndQueryStateFromProjectionStore()
    {
        var courseId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var command = new SubscribeStudentToCourse(courseId, studentId);
        var activeProjectionId = ActiveCoursesProjector.GetProjectionId(default);
        var subscriptionProjectionId = SubscribeStudentToCourseProjector.GetProjectionId(command.GetTags());

        var first = await FilinIntegrationTestHost.StartAsync(fixture);
        try
        {
            await SeedCourseAndStudentAsync(first, courseId, studentId);
            var result = await first.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token);
            Assert.True(result.IsSuccess);
            var active = await first.Mediator.QueryAsync<GetActiveCourses, ActiveCourses>(new GetActiveCourses(), Token);
            Assert.NotNull(active);

            _ = await WaitForProjectionAsync(first, activeProjectionId);
            _ = await WaitForProjectionAsync(first, subscriptionProjectionId);
        }
        finally
        {
            await first.DisposeAsync();
        }

        await using var second = await FilinIntegrationTestHost.StartAsync(fixture, resetDatabase: false);

        var duplicate = await second.Mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(command, Token);
        Assert.True(duplicate.IsFailure);
        Assert.Equal("STUDENT_ALREADY_SUBSCRIBED", duplicate.Error.Code);

        var activeCourses = await second.Mediator.QueryAsync<GetActiveCourses, ActiveCourses>(new GetActiveCourses(), Token);
        Assert.NotNull(activeCourses);
        Assert.Equal("Integration Course", activeCourses.Courses[courseId]);
    }

    static async Task SeedCourseAndStudentAsync(
        FilinIntegrationTestHost host,
        Guid courseId,
        Guid studentId)
    {
        DcbEvent[] events =
        [
            CreateEvent("CourseCreated", new DomainEvents.V1.CourseCreated(courseId, "Integration Course"), new Tag($"course:{courseId}")),
            CreateEvent("StudentRegistered", new DomainEvents.V1.StudentRegistered(studentId, "Integration Student"), new Tag($"student:{studentId}"))
        ];

        var result = await host.EventStore.AppendAsync(events, default, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Count);
    }

    static DcbEvent CreateEvent(string eventType, object payload, params Tag[] tags) => new()
    {
        EventType = new EventType(eventType),
        Tags = Tags.Create(tags),
        Payload = payload
    };

    static async Task<List<DcbEventSequenced>> ReadAllEventsAsync(FilinIntegrationTestHost host)
    {
        var events = new List<DcbEventSequenced>();

        await foreach (var @event in host.EventStore.ReadAsync(default, default).WithCancellation(Token))
        {
            events.Add(@event);
        }

        return events;
    }

    static async Task<Projection> WaitForProjectionAsync(FilinIntegrationTestHost host, ProjectionId projectionId)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);

        while (DateTime.UtcNow < deadline)
        {
            host.FlushProjections();
            var projection = await host.ProjectionStore.LoadAsync(projectionId, Token);

            if (projection is not null)
            {
                return projection;
            }

            await Task.Delay(50, Token);
        }

        throw new TimeoutException($"Projection '{projectionId}' was not persisted in time.");
    }
}
