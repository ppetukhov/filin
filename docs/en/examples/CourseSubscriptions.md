# Course Subscriptions

[English](CourseSubscriptions.md) | [Русский](../../ru/examples/CourseSubscriptions.md)

Based on [dcb.events/examples/course-subscriptions](https://dcb.events/examples/course-subscriptions/). Sample: [`samples/CourseSubscriptions`](../../../samples/CourseSubscriptions/README.md).

## Challenge

- A course accepts at most its current capacity of students.
- Capacity can change to any value different from the current one.
- A student can subscribe to at most five courses.
- A student cannot subscribe to the same course twice.

The core problem is enforcing per-course capacity and per-student subscription limits together without serializing all course and student activity.

## Traditional approaches

- **Eventual consistency:** keep separate `Course` and `Student` aggregates and validate limits against a read model, compensating later; concurrent requests can overbook a course or exceed the limit, and a student may see a subscription revoked.
- **Larger aggregate:** combine courses and students in one aggregate (for example a university or registration aggregate); consistency is strong, but every course definition, capacity change, and subscription serializes on the same stream.
- **Reservation pattern / saga:** reserve a seat and a student subscription slot before confirming; this adds multiple steps, latency, and cleanup for expired or failed reservations.

## DCB model

Events: `CourseDefined`, `CourseCapacityChanged`, `StudentSubscribedToCourse`.

Commands: `DefineCourse`, `ChangeCourseCapacity`, `SubscribeStudentToCourse`.

Projections:

- `CourseExists(course)`;
- `CourseCapacity(course)`;
- `CourseSubscriptionCount(course)`;
- `StudentSubscriptionCount(student)`;
- `StudentAlreadySubscribed(student, course)`.

`SubscribeStudentToCourse` combines `course` and `student` tags. The command reads both the course capacity/count and the student's subscriptions in one consistency boundary.

## Filin implementation

`CourseStateProjector` handles defining and changing courses. `SubscribeCourseStateProjector` projects `course` and `student` query items into maps keyed by ids; the decider checks course existence, capacity, duplicate subscription, and the five-course limit.

## Scenarios

The tests cover defining a course, changing capacity, subscribing with capacity, subscribing to a missing or full course, duplicate subscriptions, and subscribing to more than five courses.

Run:

```bash
dotnet test samples/CourseSubscriptions/CourseSubscriptions.slnx -c Release
```
