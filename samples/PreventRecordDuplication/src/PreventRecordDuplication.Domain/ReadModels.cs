using System.Collections.Immutable;

namespace PreventRecordDuplication;

public sealed record OrderPlacementState
{
    public ImmutableHashSet<string> UsedTokens { get; init; } = [];
}
