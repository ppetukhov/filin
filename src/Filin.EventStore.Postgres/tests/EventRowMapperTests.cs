using Filin.Configuration;
using Filin.EventStore.Postgres.Tests.Internal;
using Filin.Storage;

using Microsoft.Extensions.Logging.Abstractions;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class EventRowMapperTests : IDisposable
{
    readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");

    [Fact]
    public void ReadEvent_MapsRowFieldsAndTags()
    {
        var eventType = new EventType("RowMapperEvent");
        var tags = Tags.Create([new Tag("order:1"), new Tag("tenant:2")]);
        var tagHashes = new List<long>();
        var tagNames = new List<string>();
        foreach (var tag in tags)
        {
            tagHashes.Add((long)tag.Hash);
            tagNames.Add(tag.Value);
        }

        var serializer = new CapturingSerializer();
        using var reader = new TestEventDbDataReader
        {
            Position = 17,
            CreatedAt = new DateTime(2026, 12, 21, 10, 11, 12, 123),
            EventTypeHash = (int)eventType.Hash,
            EventType = eventType.Value,
            TagHashes = [.. tagHashes],
            Tags = [.. tagNames],
            Payload = "{}"u8.ToArray()
        };
        var options = CreateOptions(serializer, eventType);

        var result = EventStore.EventRowMapper.ReadEvent(reader, EventStore.Ordinals.CreateOrdinals(reader), options, NullLogger.Instance);

        Assert.Equal(17UL, result.Position.Value);
        Assert.Equal(new DateTime(2026, 12, 21, 10, 11, 12, 123, DateTimeKind.Utc), result.Timestamp.UtcDateTime);
        Assert.Equal(DateTimeKind.Utc, result.Timestamp.UtcDateTime.Kind);
        Assert.Equal(eventType, result.Event.EventType);
        Assert.Equal(tags, result.Event.Tags);
        Assert.Same(serializer.Result, result.Event.Payload);
        Assert.Equal("{}"u8.ToArray(), serializer.Input);
    }

    [Fact]
    public void ReadEvent_WhenPayloadEmpty_ThrowsCorruptedEventException()
    {
        var eventType = new EventType("CorruptedEvent");
        using var reader = new TestEventDbDataReader
        {
            Position = 23,
            CreatedAt = new DateTime(2026, 12, 21, 10, 11, 12),
            EventTypeHash = (int)eventType.Hash,
            EventType = eventType.Value,
            Payload = []
        };
        var options = CreateOptions(new CapturingSerializer(), eventType);

        var exception = Assert.Throws<EventStoreException>(() =>
            EventStore.EventRowMapper.ReadEvent(reader, EventStore.Ordinals.CreateOrdinals(reader), options, NullLogger.Instance));

        Assert.Equal("Corrupted event. Event data is null.", exception.Message);
        Assert.Equal(eventType, exception.Data[nameof(DcbEvent.EventType)]);
        Assert.True(exception.Data.Contains(nameof(DcbEvent.Payload)));
        Assert.Null(exception.Data[nameof(DcbEvent.Payload)]);
        Assert.Equal(23UL, ((EventPosition)exception.Data[nameof(DcbEventSequenced.Position)]!).Value);
        Assert.Equal(
            new DateTime(2026, 12, 21, 10, 11, 12, DateTimeKind.Utc),
            (DateTime)exception.Data[nameof(DcbEventSequenced.Timestamp)]!);
    }

    [Fact]
    public void ReadEvent_WhenTagsPresentButHashesEmpty_ReturnsEmptyTags()
    {
        var eventType = new EventType("TagsWithoutHashes");
        using var reader = new TestEventDbDataReader
        {
            EventTypeHash = (int)eventType.Hash,
            EventType = eventType.Value,
            Tags = ["tag"],
            TagHashes = []
        };
        var options = CreateOptions(new CapturingSerializer(), eventType);

        var result = EventStore.EventRowMapper.ReadEvent(reader, EventStore.Ordinals.CreateOrdinals(reader), options, NullLogger.Instance);

        Assert.True(result.Event.Tags.IsEmpty);
    }

    [Fact]
    public void ReadEvent_WhenPayloadExceedsChunkSize_ReadsAllBytes()
    {
        var eventType = new EventType("LargePayloadEvent");
        var payload = Enumerable.Range(0, 9000).Select(static i => (byte)(i % 251)).ToArray();
        using var reader = new TestEventDbDataReader
        {
            EventTypeHash = (int)eventType.Hash,
            EventType = eventType.Value,
            Payload = payload
        };
        var serializer = new CapturingSerializer();
        var options = CreateOptions(serializer, eventType);

        var result = EventStore.EventRowMapper.ReadEvent(reader, EventStore.Ordinals.CreateOrdinals(reader), options, NullLogger.Instance);

        Assert.Equal(payload, serializer.Input);
        Assert.Same(serializer.Result, result.Event.Payload);
    }

    [Fact]
    public void ReadEvent_WhenEventTypeNotMapped_ThrowsEventStoreException()
    {
        var eventType = new EventType("UnknownEvent");
        using var reader = new TestEventDbDataReader
        {
            EventTypeHash = (int)eventType.Hash,
            EventType = eventType.Value
        };
        var options = CreateOptions(new CapturingSerializer(), new EventType("MappedEvent"));

        var exception = Assert.Throws<EventStoreException>(() =>
            EventStore.EventRowMapper.ReadEvent(reader, EventStore.Ordinals.CreateOrdinals(reader), options, NullLogger.Instance));

        Assert.Equal("Unknown runtime type for EventType.", exception.Message);
        Assert.Equal(eventType, exception.Data[nameof(DcbEvent.EventType)]);
    }

    [Fact]
    public async Task DisposeQuietlyAsync_WhenDisposeThrows_SwallowsException()
    {
        await EventStore.DisposeQuietlyAsync(() => ValueTask.FromException(new InvalidOperationException("dispose failed")));
    }

    [Fact]
    public async Task DisposeQuietlyAsync_WhenDisposeSucceeds_InvokesCallback()
    {
        var called = false;

        await EventStore.DisposeQuietlyAsync(() =>
        {
            called = true;
            return ValueTask.CompletedTask;
        });

        Assert.True(called);
    }

    public void Dispose() => _dataSource.Dispose();

    EventStorePostgresOptions CreateOptions(IStorageSerializer serializer, EventType eventType) => new()
    {
        Backoff = new EventStorePostgresBackoff(),
        StorageSerializer = serializer,
        DataSource = _dataSource,
        EventTypes = { [eventType] = typeof(object) }
    };

    sealed class CapturingSerializer : IStorageSerializer
    {
        public object Result { get; } = new();
        public byte[]? Input { get; private set; }

        public Span<byte> Serialize(object input) => [];

        public object Deserialize(Type returnType, Span<byte> input)
        {
            Input = input.ToArray();
            return Result;
        }
    }
}
