# Course Subscriptions — Dynamic Consistency Boundaries (DCB) with Filin

[English](Edu.md) | [Русский](../../ru/examples/Edu.md)

This repository contains a complete, production-ready implementation of the **Course Subscriptions** example based on the specification from [dcb.events/examples/course-subscriptions/](https://dcb.events/examples/course-subscriptions/) (inspired by Sara Pellegrini's article "Killing the Aggregate"), implemented using the **Filin** Event Sourcing library and **Dynamic Consistency Boundaries (DCB)**.

---

## 🎯 Challenge

In a course subscription system, business domain rules often span multiple domain concepts simultaneously:

1. **Course Creation & Capacity Limits**: A course has a defined student capacity ($N$). A course cannot accept more students than its maximum capacity allows (`CourseSubscriptionCount < CourseCapacity`).
2. **Dynamic Course Capacity**: The capacity ($N$) of a course can be changed at any time to any positive integer, or default to a standard limit (e.g., 25).
3. **Per-Student Subscription Limits**: A student cannot be subscribed to more than a maximum allowed number of active courses (e.g., **10 active subscriptions**).
4. **Duplicate Subscription Prevention**: A student cannot subscribe to the exact same course twice.
5. **Global Name Uniqueness**: Course names must remain unique across all active courses in the domain.

### The Core Problem in Event Sourcing & DDD:

How do you enforce strong consistency across multiple entities (e.g., verifying `Course` capacity AND `Student` active subscription count during `SubscribeStudentToCourse`) without:
- Creating a single massive aggregate root that causes high database lock contention?
- Introducing race conditions where a student concurrently subscribes to more than the permitted limit or a course becomes overbooked?
- Relying on eventual consistency and complex compensation logic for critical business invariants?

---

## 🏛 Traditional Approaches

Historically, domain-driven architectures handle multi-entity invariants through one of three trade-offs:

### 1. Monolithic Aggregate Root (e.g., `University` Aggregate)

- **Mechanism**: Group all courses and student subscriptions into a single `UniversityAggregate` or `RegistrationSystemAggregate`.
- **Drawback**: Every command (`CreateCourse`, `SubscribeStudentToCourse`, `ChangeCourseCapacity`) locks the entire registration system. Under concurrent requests, optimistic concurrency exceptions skyrocket, severely degrading performance and throughput.

### 2. Sagas / Process Managers with Eventual Consistency

- **Mechanism**: Execute commands against individual `Course` and `Student` aggregates independently. Turn invariants into soft constraints verified against a read model, issuing compensating actions (e.g., revoking enrollment asynchronously) if rules are violated under concurrency.
- **Drawback**: High operational complexity, poor user experience (a student receives a confirmation message only to have their course subscription revoked later due to overbooking), and potential real-world state conflicts.

### 3. Database-Level Relational Locks / Out-of-Band Queries

- **Mechanism**: Query relational read tables with SQL pessimistic locks (`SELECT FOR UPDATE`) before emitting events.
- **Drawback**: Breaks Event Sourcing principles, couples decision logic to database storage implementations, and bypasses aggregate boundary isolation guarantees.

---

## ⚡ Filin Approaches (Dynamic Consistency Boundaries)

The **Filin** library solves this fundamental challenge using **Dynamic Consistency Boundaries (DCB)**. Instead of fixed, static aggregate roots, consistency boundaries are dynamically constructed based on event tags assigned to commands and events.

### Key Concepts in Filin:

#### 1. Dynamic Tag-Based Boundaries

Commands declare affected domain tags via attributes:
```csharp
public sealed partial record SubscribeStudentToCourse(
    [EventTag("course")] CourseId CourseId,
    [EventTag("student")] StudentId StudentId) : ICommand<StudentCourseSubscriptionState>;
```
When `SubscribeStudentToCourse` is executed, Filin dynamically forms a consistency boundary containing events tagged with `course:{courseId}` **AND** `student:{studentId}`. This guarantees strong consistency across both entities during command evaluation without locking unrelated courses or students.

#### 2. Specialized Decision States & Deciders

Instead of loading full aggregate state into memory, `SubscribeStudentToCourseProjector` projects only the events matching the dynamic tags into a lightweight decision state (`StudentCourseSubscriptionState`):
```csharp
public sealed record StudentCourseSubscriptionState
{
    public StudentId StudentId { get; init; }
    public CourseId CourseId { get; init; }
    public ImmutableHashSet<CourseId> SubscribedCourseIds { get; init; } = [];
    public uint CourseCapacity { get; init; }
    public uint CourseSubscriptionCount { get; init; }
}
```
The decider validates all invariants deterministically:
```csharp
public static DecideResult Decide(SubscribeStudentToCourse command, StudentCourseSubscriptionState state)
{
    if (!state.StudentExists)
        return DomainErrors.Student.NotFound(command.StudentId);

    if (!state.CourseExists)
        return DomainErrors.Course.NotFound(command.CourseId);

    if (state.SubscribedCourseIds.Count >= MaxStudentSubscriptions)
        return DomainErrors.Student.SubscriptionLimitReached(command.StudentId, MaxStudentSubscriptions);

    if (state.IsCourseFull)
        return DomainErrors.Course.SubscriptionLimitReached(command.CourseId, state.CourseCapacity);

    if (state.IsAlreadySubscribed)
        return DomainErrors.Student.AlreadySubscribed(command.StudentId, command.CourseId);

    return new V1.StudentSubscribed(CourseId: command.CourseId, StudentId: command.StudentId)
                    .ToDcbEvent(command.GetTags());
}
```

#### 3. Course Name Uniqueness Boundaries (`CreateCourse` & `RenameCourse`)

To enforce domain-wide uniqueness for course names, the `CreateCourse` command uses a dedicated `course_name` event tag:
```csharp
public sealed partial record CreateCourse(
    [EventTag("course")] CourseId CourseId,
    [EventTag("course_name")] string Name) : ICommand<CreateCourseState>;
```
`CreateCourseStateProjector` queries events tagged with `course_name:{name}`, allowing `CreateCourseDecider` to reject duplicate names cleanly.

#### 4. FailFast Projectors

All projectors enforce the **FailFast** principle by throwing `UnexpectedEventTypeException` when encountering unknown or unexpected event types:
```csharp
var evt => throw new UnexpectedEventTypeException(evt?.GetType())
```

#### 5. DomainErrors Factory

Business rule violations return explicit, strongly-typed `DecideResult` instances via `DomainErrors`, mapping directly to HTTP `422 Unprocessable Entity` RFC 7807 `ProblemDetails` responses.

#### 6. In-Memory Projections

`CreateCourseStateProjector` (only a few `CourseCreated`/`CourseRenamed` events per course name) and `RegisterStudentProjector` (a single `StudentRegistered` event) are marked `InMemoryOnly = true`. Replaying these small event sets is cheaper than loading and saving their projections in `IProjectionStore`; larger projections stay persistent and `Playground.Web` still registers `AddProjectionStoreAdoNet()`.

---

## 🌐 REST API Endpoints Overview

- `GET /edu/courses` — Get all active courses (`200 OK`)
- `POST /edu/courses` — Create a new course (`201 Created`)
- `GET /edu/courses/{courseId}/students` — Get active subscriptions for a course (`200 OK`)
- `POST /edu/courses/{courseId}/students` — Subscribe a student to a course (`200 OK`)
- `GET /edu/students` — Get all active students (`200 OK`)
- `POST /edu/students` — Register a student account (`201 Created`)
- `GET /edu/students/{studentId}` — Get student account details (`200 OK`)

---

## 💡 Conclusion

The **Filin Approach (DCB)** resolves the classic trade-off between consistency and concurrency in Event-Sourced architectures:

1. **High Concurrency**: Unrelated courses and students execute completely in parallel without lock contention.
2. **Strong Invariant Guarantees**: Multi-entity rules (such as per-student subscription limits, course capacity, and duplicate subscription prevention) are guaranteed strongly consistent within their dynamic boundary.
3. **Clean Domain Logic**: Deciders and projectors remain pure, side-effect-free, and highly testable functions.
4. **Declarative Boundaries**: Boundaries are configured declaratively using attributes (`[EventTag]`, `[QueryTagParameters]`), eliminating boilerplate storage locking code.
