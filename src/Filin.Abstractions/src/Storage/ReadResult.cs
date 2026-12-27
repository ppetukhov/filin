namespace Filin.Storage;

/// <summary>
/// Represents a materialized event store read result paired with the global store checkpoint
/// captured from the same consistent snapshot.
/// </summary>
/// <param name="Events">The materialized events matching the query.</param>
/// <param name="Checkpoint">
/// The position of the last event in the entire event store at the time of the read,
/// regardless of whether it matched the query.
/// </param>
public readonly record struct ReadResult(IReadOnlyList<DcbEventSequenced> Events, EventPosition Checkpoint);
