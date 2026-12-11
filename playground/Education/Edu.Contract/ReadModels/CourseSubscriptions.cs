using System.Collections.Immutable;

namespace Edu.ReadModels;

/// <summary>
/// Represents the read model containing the students subscribed to a course.
/// </summary>
public sealed record CourseSubscriptions
{
    /// <summary>
    /// Gets the unique identifier of the course.
    /// </summary>
    public required CourseId CourseId { get; init; }

    /// <summary>
    /// Gets the collection of unique identifiers for the subscribed students.
    /// </summary>
    public required ImmutableHashSet<StudentId> Students { get; init; }
}
