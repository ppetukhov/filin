using System.Text.Json;

using Filin.EventStore.Postgres.Internal;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class PgEventPayloadTests
{
    [Fact]
    public void ToEventSequenced_MapsAllFields()
    {
        var eventType = new EventType("OrderPlaced");
        var tags = Tags.Create([new Tag("order:1"), new Tag("tenant:7")]);
        var tagHashes = new List<long>();
        var tagNames = new List<string>();
        foreach (var tag in tags)
        {
            tagHashes.Add((long)tag.Hash);
            tagNames.Add(tag.Value);
        }

        var payload = JsonSerializer.Serialize(new
        {
            position = 42L,
            created_at = "2026-12-21T10:11:12.123",
            event_type_hash = (int)eventType.Hash,
            event_type = eventType.Value,
            tag_hashes = tagHashes,
            tags = tagNames
        });

        var pgPayload = JsonSerializer.Deserialize(payload, PgStoreJsonSerializerContext.Default.PgEventPayload);
        Assert.NotNull(pgPayload);

        var sequenced = pgPayload.ToEventSequenced();

        Assert.Equal(42UL, sequenced.Position.Value);
        Assert.Equal(new DateTime(2026, 12, 21, 10, 11, 12, 123, DateTimeKind.Utc), sequenced.Timestamp.UtcDateTime);
        Assert.Equal(DateTimeKind.Utc, sequenced.Timestamp.UtcDateTime.Kind);
        Assert.Equal(eventType, sequenced.Event.EventType);
        Assert.Equal(tags, sequenced.Event.Tags);
        Assert.NotNull(sequenced.Event.Payload);
    }

    [Fact]
    public void ToEventSequenced_WhenNoTags_MapsDefaultTags()
    {
        var eventType = new EventType("NoTags");
        var payload = JsonSerializer.Serialize(new
        {
            position = 1L,
            created_at = "2026-01-02T03:04:05",
            event_type_hash = (int)eventType.Hash,
            event_type = eventType.Value,
            tag_hashes = (long[]?)null,
            tags = (string[]?)null
        });

        var pgPayload = JsonSerializer.Deserialize(payload, PgStoreJsonSerializerContext.Default.PgEventPayload);
        Assert.NotNull(pgPayload);

        var sequenced = pgPayload.ToEventSequenced();

        Assert.True(sequenced.Event.Tags.IsEmpty);
        Assert.Equal(eventType, sequenced.Event.EventType);
        Assert.Equal(DateTimeKind.Utc, sequenced.Timestamp.UtcDateTime.Kind);
    }

    [Fact]
    public void ToEventSequenced_WhenTagArraysEmpty_MapsDefaultTags()
    {
        var eventType = new EventType("EmptyTags");
        var payload = $$"""
            {
              "position": 2,
              "created_at": "2026-01-02T03:04:05",
              "event_type_hash": {{eventType.Hash}},
              "event_type": "{{eventType.Value}}",
              "tag_hashes": [],
              "tags": []
            }
            """;

        var pgPayload = JsonSerializer.Deserialize(payload, PgStoreJsonSerializerContext.Default.PgEventPayload);
        Assert.NotNull(pgPayload);

        var sequenced = pgPayload.ToEventSequenced();

        Assert.True(sequenced.Event.Tags.IsEmpty);
    }

    [Fact]
    public void Deserialize_WhenRequiredEventTypeMissing_Throws()
    {
        _ = Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize("""{"position":1}""", PgStoreJsonSerializerContext.Default.PgEventPayload));
    }

    [Fact]
    public void Deserialize_WhenJsonNull_ReturnsNull()
    {
        var payload = JsonSerializer.Deserialize("null", PgStoreJsonSerializerContext.Default.PgEventPayload);

        Assert.Null(payload);
    }
}
