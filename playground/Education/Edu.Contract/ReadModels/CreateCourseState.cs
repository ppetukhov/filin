using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Edu.ReadModels;

/// <summary>
/// Represents the domain read-state of active course id and name.
/// </summary>
public sealed record CreateCourseState
{
    /// <summary>
    /// Gets the unique identifier of the target course, if initialized.
    /// </summary>
    [JsonPropertyName("id")]
    public CourseId? CourseId { get; init; }

    /// <summary>
    /// Current course name.
    /// </summary>
    [JsonPropertyName("name")]
    public string? CourseName { get; init; }

    /// <summary>
    /// Gets the set of existing course names for uniqueness validation.
    /// </summary>
    [JsonPropertyName("exist_names")]
    public ImmutableHashSet<string>? ExistNames { get; init; }
}
