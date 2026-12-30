using System.Collections.Immutable;

namespace UniqueUsername;

public static class UsernameRetention
{
    public static readonly TimeSpan Duration = TimeSpan.FromDays(3);
}

public sealed record UsernameKnowledge
{
    public ImmutableDictionary<string, bool> Taken { get; init; } = [];

    public ImmutableDictionary<string, DateTimeOffset> ReleasedAt { get; init; } = [];

    public bool IsTaken(string username) => Taken.GetValueOrDefault(username);

    public DateTimeOffset? RetainedUntil(string username) =>
        ReleasedAt.TryGetValue(username, out var releasedAt)
            ? releasedAt.Add(UsernameRetention.Duration)
            : null;
}

public sealed record UsernameState
{
    public UsernameKnowledge Knowledge { get; init; } = new();
}

public sealed record UsernameChangeState
{
    public UsernameKnowledge Knowledge { get; init; } = new();
}
