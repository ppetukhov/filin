using Edu.ReadModels;

using Filin;

namespace Edu.UseCases;

/// <summary>
/// Represents a query to retrieve the active students subscribed to a specific course.
/// </summary>
/// <param name="CourseId">The unique identifier of the course.</param>
public sealed partial record GetCourseSubscriptions(
    [EventTag("course")] CourseId CourseId) : IQuery<CourseSubscriptions>;
