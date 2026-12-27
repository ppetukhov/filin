using Filin.Configuration;
using Filin.EventStore.Postgres.Tests.Internal;

using Microsoft.Extensions.Logging.Abstractions;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class ReadWithCheckpointTests : IDisposable
{
    static readonly EventType FirstEventType = new("CheckpointFirstEvent");
    static readonly EventType SecondEventType = new("CheckpointSecondEvent");

    readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");

    [Fact]
    public async Task ReadResultAsync_WhenReaderHasNoRows_ReturnsEmptyEventsAndDefaultCheckpoint()
    {
        using var reader = new TestCheckpointDbDataReader();
        var options = CreateOptions(FirstEventType);

        var result = await EventStore.EventRowMapper.ReadResultAsync(reader, options, NullLogger.Instance, CancellationToken.None);

        Assert.Empty(result.Events);
        Assert.Equal(default, result.Checkpoint);
    }

    [Fact]
    public async Task ReadResultAsync_WhenRowRepresentsZeroMatches_ReturnsEmptyEventsAndCheckpoint()
    {
        using var reader = new TestCheckpointDbDataReader(new TestCheckpointRow { Checkpoint = 42 });
        var options = CreateOptions(FirstEventType);

        var result = await EventStore.EventRowMapper.ReadResultAsync(reader, options, NullLogger.Instance, CancellationToken.None);

        Assert.Empty(result.Events);
        Assert.Equal(new EventPosition(42), result.Checkpoint);
    }

    [Fact]
    public async Task ReadResultAsync_WhenEventsPresent_MaterializesEventsAndCapturesCheckpoint()
    {
        var firstTag = new Tag("copy:1");
        var secondTag = new Tag("member:2");
        var firstTags = Tags.Create([firstTag]);
        var secondTags = Tags.Create([secondTag]);
        using var reader = new TestCheckpointDbDataReader(
            new TestCheckpointRow
            {
                Position = 3,
                CreatedAt = new DateTime(2026, 12, 21, 10, 11, 12, DateTimeKind.Unspecified),
                EventTypeHash = (int)FirstEventType.Hash,
                EventType = FirstEventType.Value,
                TagHashes = [(long)firstTag.Hash],
                Tags = [firstTag.Value],
                Payload = "{\"a\":1}"u8.ToArray(),
                Checkpoint = 12
            },
            new TestCheckpointRow
            {
                Position = 9,
                CreatedAt = new DateTime(2026, 12, 21, 10, 12, 13, DateTimeKind.Unspecified),
                EventTypeHash = (int)SecondEventType.Hash,
                EventType = SecondEventType.Value,
                TagHashes = [(long)secondTag.Hash],
                Tags = [secondTag.Value],
                Payload = "{\"b\":2}"u8.ToArray(),
                Checkpoint = 12
            });
        var options = CreateOptions(FirstEventType, SecondEventType);

        var result = await EventStore.EventRowMapper.ReadResultAsync(reader, options, NullLogger.Instance, CancellationToken.None);

        Assert.Equal(new EventPosition(12), result.Checkpoint);
        Assert.Equal([3UL, 9UL], result.Events.Select(static e => e.Position.Value));
        Assert.Equal([FirstEventType, SecondEventType], result.Events.Select(static e => e.Event.EventType));
        Assert.Equal(firstTags, result.Events[0].Event.Tags);
        Assert.Equal(secondTags, result.Events[1].Event.Tags);
        Assert.Equal(
            new DateTime(2026, 12, 21, 10, 11, 12, DateTimeKind.Utc),
            result.Events[0].Timestamp.UtcDateTime);
    }

    [Fact]
    public async Task ReadResultAsync_WhenEventTypeIsNotMapped_ThrowsEventStoreException()
    {
        using var reader = new TestCheckpointDbDataReader(new TestCheckpointRow
        {
            Position = 1,
            EventTypeHash = (int)SecondEventType.Hash,
            EventType = SecondEventType.Value,
            Checkpoint = 1
        });
        var options = CreateOptions(FirstEventType);

        var exception = await Assert.ThrowsAsync<EventStoreException>(() =>
            EventStore.EventRowMapper.ReadResultAsync(reader, options, NullLogger.Instance, CancellationToken.None));

        Assert.Contains("Unknown runtime type", exception.Message, StringComparison.Ordinal);
    }

    public void Dispose() => _dataSource.Dispose();

    EventStorePostgresOptions CreateOptions(params EventType[] eventTypes)
    {
        var options = new EventStorePostgresOptions
        {
            Backoff = new EventStorePostgresBackoff(),
            StorageSerializer = new TestStorageSerializer(),
            DataSource = _dataSource
        };

        foreach (var eventType in eventTypes)
        {
            options.EventTypes[eventType] = typeof(object);
        }

        return options;
    }
}
