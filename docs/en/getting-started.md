# Getting Started

[English](getting-started.md) | [Русский](../ru/getting-started.md)

This guide walks through a minimal, runnable Filin application. The complete source code lives in [`samples/QuickStart`](../../samples/QuickStart).

## Requirements

- .NET 11 SDK (NuGet packages support `net10.0` and `net11.0`; the sample application targets `net11.0`).
- PostgreSQL with the `pg_cron` extension available. `pg_cron` must be preloaded (`shared_preload_libraries = 'pg_cron'` in `postgresql.conf`, followed by a PostgreSQL restart). The event store schema script also creates a scheduled partition-maintenance job.
- Permission to run the schema scripts (the event store script creates the `pg_cron` extension and a cron job; in production run it as the database owner).

## 1. Install the packages

```bash
dotnet add package Filin
dotnet add package Filin.EventStore.Postgres
dotnet add package Filin.ProjectionStore.AdoNet
```

`Filin` pulls in `Filin.Abstractions` (which also carries the source generator), and `Filin.EventStore.Postgres` references `Npgsql`, so you do not need to add `Npgsql` explicitly unless your own code uses Npgsql types directly.

## 2. Apply the database scripts

Run the packaged scripts against the target database:

```bash
psql -d filin -f src/Filin.EventStore.Postgres/src/Scripts/PostgreSQL-EventStore.sql
psql -d filin -f src/Filin.ProjectionStore.AdoNet/src/Scripts/PostgreSQL-ProjectionStore.sql
```

Both scripts are also packed into their NuGet packages under `/scripts/` (`PostgreSQL-EventStore.sql`, `PostgreSQL-ProjectionStore.sql`).

The scripts create unqualified objects in the current `search_path` (normally `public`). If you use dedicated schemas and roles, configure the connection string or role `search_path` accordingly.

## 3. Configure Filin

Register Filin and both PostgreSQL stores in `Program.cs`:

```csharp
using Filin.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddFilin()
    .AddEventStorePostgres()
    .AddProjectionStoreAdoNet()
    // Every assembly containing generated providers must be registered.
    .AddTypeManifestAssembly(typeof(DomainEvents.V1.CourseCreated).Assembly);

var app = builder.Build();
```

Configure connection names in `appsettings.json` (or use environment variables or user secrets for credentials):

```json
{
  "ConnectionStrings": {
    "QuickStart": "Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
  },
  "Filin": {
    "EventStore": {
      "ConnectionName": "QuickStart"
    },
    "ProjectionStore": {
      "ConnectionName": "QuickStart",
      "Invariant": "Npgsql"
    }
  }
}
```

`Invariant` defaults to `Npgsql`; it can be omitted. Instead of `ConnectionName`, each store also accepts a `ConnectionString` directly. Do not commit real credentials — use `dotnet user-secrets` or environment variables such as `ConnectionStrings__QuickStart`.

## 4. Define events, commands, states, projectors, and deciders

Events and commands use attributes and must be `partial` so the source generator can emit `GetTags()` and `ToDcbEvent()`:

<!-- snippet:events -->
```csharp
using Filin;

namespace QuickStart;

public static partial class DomainEvents
{
    public static partial class V1
    {
        [EventType("CourseCreated")]
        public sealed record CourseCreated(
            [EventTag("course")] Guid CourseId,
            [EventTag("course_name")] string Name);

        [EventType("StudentRegistered")]
        public sealed record StudentRegistered(
            [EventTag("student")] Guid StudentId,
            string Name);

        [EventType("StudentSubscribed")]
        public sealed record StudentSubscribed(
            [EventTag("course")] Guid CourseId,
            [EventTag("student")] Guid StudentId);
    }
}
```
<!-- endsnippet -->

<!-- snippet:subscribe-command -->
```csharp
public sealed partial record SubscribeStudentToCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("student")] Guid StudentId) : ICommand<StudentCourseSubscriptionState>;
```
<!-- endsnippet -->

<!-- snippet:subscription-state -->
```csharp
public sealed record StudentCourseSubscriptionState
{
    [JsonPropertyName("student_id")]
    public Guid StudentId { get; init; }

    [JsonPropertyName("course_id")]
    public Guid CourseId { get; init; }

    [JsonPropertyName("subscribed_course_ids")]
    public ImmutableHashSet<Guid> SubscribedCourseIds { get; init; } = [];
}
```
<!-- endsnippet -->

The projector declares which event types and tag parameters build each query part. Its `Project` overloads take the sequenced event first:

<!-- snippet:subscribe-projector -->
```csharp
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
```
<!-- endsnippet -->

`UnexpectedEventTypeException` is not part of the Filin packages; define your own exception deriving from `ProjectorException` (the sample does this), or throw `ProjectorException` from a custom derived type.

Set `InMemoryOnly = true` on `[Projector]` to keep a projection out of `IProjectionStore`: the mediator skips projection store loads and saves, rebuilds state from events on cache misses, and still caches it in memory. Existing stored rows are ignored; if all projectors are in-memory or are chained descriptors (chain state is never persisted), you can omit `AddProjectionStoreAdoNet()`. The QuickStart marks `CreateCourseProjector` and `RegisterStudentProjector` as in-memory because they see only a few small events; larger projections keep default persistence. For chained reads with derived stage tags, see [Chained Reads](chained-reads.md).

<!-- snippet:decider -->
```csharp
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
```
<!-- endsnippet -->

<!-- snippet:domain-errors -->
```csharp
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
```
<!-- endsnippet -->

## 5. Execute commands and queries

Domain invariant violations are returned as a failed `ExecuteResult` (`IsSuccess == false`), not as exceptions. Map them to HTTP 422 with RFC 7807 Problem Details:

<!-- snippet:subscribe-endpoint -->
```csharp
app.MapPost("/api/courses/{courseId:guid}/subscriptions", async (
    Guid courseId,
    SubscribeRequest request,
    IMediator mediator,
    CancellationToken cancellationToken) =>
{
    var command = new SubscribeStudentToCourse(courseId, request.StudentId);

    var result = await mediator.ExecuteAsync<SubscribeStudentToCourse, StudentCourseSubscriptionState>(
        command,
        cancellationToken);

    if (result.IsSuccess)
    {
        return Results.Ok(result.State);
    }

    return Results.Problem(
        detail: result.Error.Message,
        statusCode: StatusCodes.Status422UnprocessableEntity,
        title: "Business Rule Violation",
        extensions: new Dictionary<string, object?>
        {
            ["code"] = result.Error.Code
        });
});
```
<!-- endsnippet -->

Queries use the same pipeline through `IMediator.QueryAsync<TQuery, TProjection>`:

<!-- snippet:query -->
```csharp
public sealed partial record GetActiveCourses : IQuery<ActiveCourses>;
```
<!-- endsnippet -->

<!-- snippet:active-courses-projector -->
```csharp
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
```
<!-- endsnippet -->

## Run the sample locally

From the repository root, start the development database from the Compose file under `eng/docker` and run the sample:

```bash
cp .env.example .env
docker compose --env-file .env -f eng/docker/docker-compose.yml -p filin-quickstart up -d --build db
dotnet run --project samples/QuickStart/src/QuickStart.Web
```

The sample's default `appsettings.json` uses the Compose database roles and database `filin`. If you use a standalone PostgreSQL instance with the scripts from step 2, override both connection strings, for example:

```bash
export ConnectionStrings__EventStore="Host=localhost;Port=5432;Database=filin;Username=postgres;Password=postgres"
export ConnectionStrings__ProjectionStore="$ConnectionStrings__EventStore"
dotnet run --project samples/QuickStart/src/QuickStart.Web
```

Create a course, register a student, subscribe the student, and query active courses:

```bash
curl -X POST http://localhost:5000/api/courses -H "Content-Type: application/json" -d '{"courseId":"11111111-1111-1111-1111-111111111111","name":"C#"}'
curl -X POST http://localhost:5000/api/students -H "Content-Type: application/json" -d '{"studentId":"22222222-2222-2222-2222-222222222222","name":"Alice"}'
curl -X POST http://localhost:5000/api/courses/11111111-1111-1111-1111-111111111111/subscriptions -H "Content-Type: application/json" -d '{"studentId":"22222222-2222-2222-2222-222222222222"}'
curl http://localhost:5000/api/courses
```

Next: [Architecture](architecture.md) · [Examples](examples/README.md) · [Benchmarks](benchmarks.md)
