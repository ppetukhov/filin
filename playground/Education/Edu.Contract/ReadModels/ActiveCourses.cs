using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Edu.ReadModels;

/// <summary>
/// Represents the domain read-state containing all active courses.
/// </summary>
public sealed record ActiveCourses
{
    /// <summary>
    /// Gets the collection of active courses mapped by their unique identifiers and names.
    /// </summary>
    /// <example>
    /// {
    ///   "3fa85f64-5717-4562-b3fc-2c963f66afa6": "C# for Beginners",
    ///   "7c9e6679-7425-40de-944b-e07fc1f90ae7": "Microservices Architecture"
    /// }
    /// </example>
    [JsonPropertyName("courses")]
    public required ImmutableDictionary<CourseId, string> Courses { get; init; }
}
