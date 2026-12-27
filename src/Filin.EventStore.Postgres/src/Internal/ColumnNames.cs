namespace Filin.EventStore.Postgres.Internal;

static class ColumnNames
{
    internal const string Position = "position";
    internal const string CreatedAt = "created_at";
    internal const string EventTypeHash = "event_type_hash";
    internal const string EventType = "event_type";
    internal const string TagHashes = "tag_hashes";
    internal const string Tags = "tags";
    internal const string Payload = "payload";
    internal const string Checkpoint = "checkpoint";
}
