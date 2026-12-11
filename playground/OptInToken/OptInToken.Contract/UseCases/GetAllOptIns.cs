using Filin;

using OptInToken.ReadModels;

namespace OptInToken.UseCases;

/// <summary>
/// Query to retrieve all opt-in registrations in the system.
/// </summary>
public sealed record GetAllOptIns : IQuery<OptInsView>
{
    /// <inheritdoc/>
    public Tags GetTags() => [];
}
