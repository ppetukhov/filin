using System.Text.Json.Serialization;

namespace Filin.EventStore.Postgres.Internal;

[JsonSourceGenerationOptions]
[JsonSerializable(typeof(PgEventPayload))]
sealed partial class PgStoreJsonSerializerContext : JsonSerializerContext
{
}
