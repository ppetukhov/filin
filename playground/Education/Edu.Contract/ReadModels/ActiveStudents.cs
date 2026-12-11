using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Edu.ReadModels;

/// <summary>
/// Represents the domain read-state containing all students.
/// </summary>
public sealed record ActiveStudents
{
    /// <summary>
    /// Gets the collection of students mapped by their unique identifiers and names.
    /// </summary>
    /// <example>
    /// {
    ///   "94874fba-2c93-46e7-80fb-01a480cc77bb": "Roy A. Wilson",
    ///   "34d9bb93-1f0a-46c6-9f36-465324657261": "Claude A. Montgomery"
    /// }
    /// </example>
    [JsonPropertyName("students")]
    public required ImmutableDictionary<StudentId, string> Students { get; init; }
}
