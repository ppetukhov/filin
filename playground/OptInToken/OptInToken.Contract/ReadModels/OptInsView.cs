using System.Collections.Immutable;

namespace OptInToken.ReadModels;

/// <summary>
/// Read model collection representing all opt-in registrations.
/// </summary>
public sealed record OptInsView
{
    /// <summary>Gets the collection of opt-in views.</summary>
    public ImmutableArray<OptInView> OptIns { get; init; } = [];
}
