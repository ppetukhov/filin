using Filin;

namespace CourseSubscriptions;

public sealed partial record DefineCourse(
    [EventTag("course")] string CourseId,
    int Capacity) : ICommand<CourseState>;

public sealed partial record ChangeCourseCapacity(
    [EventTag("course")] string CourseId,
    int NewCapacity) : ICommand<CourseState>;

public sealed partial record SubscribeStudentToCourse(
    [EventTag("student")] string StudentId,
    [EventTag("course")] string CourseId) : ICommand<SubscribeCourseState>;
