using System.Collections.Immutable;

namespace CourseSubscriptions;

public sealed record CourseState
{
    public ImmutableHashSet<string> ExistingCourses { get; init; } = [];

    public ImmutableDictionary<string, int> Capacities { get; init; } = [];
}

public sealed record SubscribeCourseState
{
    public ImmutableHashSet<string> ExistingCourses { get; init; } = [];

    public ImmutableDictionary<string, int> Capacities { get; init; } = [];

    public ImmutableDictionary<string, int> CourseSubscriptionCounts { get; init; } = [];

    public ImmutableDictionary<string, int> StudentSubscriptionCounts { get; init; } = [];

    public ImmutableHashSet<(string StudentId, string CourseId)> Subscriptions { get; init; } = [];
}
