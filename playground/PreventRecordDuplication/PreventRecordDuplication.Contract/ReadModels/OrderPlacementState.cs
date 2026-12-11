namespace PreventRecordDuplication.ReadModels;

/// <summary>
/// Decision state required to validate idempotency token constraints within a dynamic consistency boundary.
/// </summary>
public sealed record OrderPlacementState
{
    /// <summary>Gets a value indicating whether the idempotency token was already used.</summary>
    public bool IsTokenUsed { get; init; }
}
