using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace QuickStart;

// <snippet:course-name-state>
public sealed record CourseNameState
{
    [JsonPropertyName("course_id")]
    public Guid? CourseId { get; init; }

    [JsonPropertyName("course_name")]
    public string? CourseName { get; init; }

    [JsonPropertyName("existing_names")]
    public ImmutableHashSet<string> ExistingNames { get; init; } =
        ImmutableHashSet<string>.Empty.WithComparer(StringComparer.OrdinalIgnoreCase);
}
// </snippet:course-name-state>

// <snippet:student-registration-state>
public sealed record StudentRegistrationState
{
    [JsonPropertyName("student_id")]
    public Guid StudentId { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
// </snippet:student-registration-state>

// <snippet:subscription-state>
public sealed record StudentCourseSubscriptionState
{
    [JsonPropertyName("student_id")]
    public Guid StudentId { get; init; }

    [JsonPropertyName("course_id")]
    public Guid CourseId { get; init; }

    [JsonPropertyName("subscribed_course_ids")]
    public ImmutableHashSet<Guid> SubscribedCourseIds { get; init; } = [];
}
// </snippet:subscription-state>

// <snippet:active-courses>
public sealed record ActiveCourses
{
    [JsonPropertyName("courses")]
    public required ImmutableDictionary<Guid, string> Courses { get; init; }
}
// </snippet:active-courses>
