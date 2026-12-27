using Filin.Storage;

using Xunit;

namespace Filin.EventStore.Postgres.Tests.Integration;

[Trait("Category", "Integration")]
public sealed class EventStorePostgresIntegrationTests(EventStorePostgresFixture fixture)
    : IClassFixture<EventStorePostgresFixture>
{
    static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AppendAndRead_SingleEvent_RoundTripsPayloadTagsAndTimestamp()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var tag = NewTag("single");
        var payload = new EventStoreTestPayload("Привет, мир", 7, new string('x', 6000) + "\n\"quoted\"");
        var dcbEvent = CreateEvent(IntegrationTestEvents.TestEventType, payload, tag);

        var appendResult = await host.Store.AppendAsync(dcbEvent, default, CancellationToken);

        Assert.True(appendResult.IsSuccess);
        Assert.False(appendResult.IsConflict);
        Assert.Equal(1, appendResult.Count);
        var appended = appendResult[0];
        Assert.Equal(1UL, appended.Position.Value);
        Assert.Equal(DateTimeKind.Utc, appended.Timestamp.UtcDateTime.Kind);

        var events = await ReadAllAsync(
            host.Store.ReadAsync(new DcbQuery(new DcbQueryItem(IntegrationTestEvents.TestEventType)), default),
            CancellationToken);

        var read = Assert.Single(events);
        Assert.Equal(appended.Position, read.Position);
        Assert.Equal(appended.Timestamp.UtcDateTime, read.Timestamp.UtcDateTime);
        Assert.Equal(IntegrationTestEvents.TestEventType, read.Event.EventType);
        Assert.Equal(Tags.Create([tag]), read.Event.Tags);
        Assert.Equal(payload, Assert.IsType<EventStoreTestPayload>(read.Event.Payload));
    }

    [Fact]
    public async Task Append_EmptyCollection_BatchAndSingle_PreserveOrderAndPositions()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var tag = NewTag("batch");

        var emptyResult = await host.Store.AppendAsync([], default, CancellationToken);
        Assert.Equal(AppendResult.Empty, emptyResult);
        Assert.Equal(0, emptyResult.Count);

        var events = new[]
        {
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("first", 1), tag),
            CreateEvent(IntegrationTestEvents.OtherEventType, new EventStoreTestPayload("second", 2), tag)
        };

        var batchResult = await host.Store.AppendAsync(events, default, CancellationToken);

        Assert.True(batchResult.IsSuccess);
        Assert.Equal(2, batchResult.Count);
        Assert.Equal(1UL, batchResult[0].Position.Value);
        Assert.Equal(2UL, batchResult[1].Position.Value);
        Assert.Equal(new EventStoreTestPayload("first", 1), batchResult[0].Event.Payload);
        Assert.Equal(new EventStoreTestPayload("second", 2), batchResult[1].Event.Payload);

        var readAll = await ReadAllAsync(host.Store.ReadAsync(default, default), CancellationToken);
        Assert.Equal([1UL, 2UL], readAll.Select(static e => e.Position.Value));
        Assert.Equal(["first", "second"], readAll.Select(static e => ((EventStoreTestPayload)e.Event.Payload).Name));

        var singleResult = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("third", 3), tag),
            default,
            CancellationToken);

        Assert.True(singleResult.IsSuccess);
        Assert.Equal(3UL, singleResult[0].Position.Value);
    }

    [Fact]
    public async Task Append_ConflictConditions_AndAfterPosition_AreEvaluatedByDatabase()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var resourceTag = NewTag("resource");
        var tenant1 = NewTag("tenant1");
        var tenant2 = NewTag("tenant2");
        var unrelatedTag = NewTag("unrelated");

        var first = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("first", 1), resourceTag, tenant1),
            default,
            CancellationToken);
        Assert.True(first.IsSuccess);
        Assert.Equal(1UL, first[0].Position.Value);

        var andCondition = new AppendCondition(
            new DcbQuery(new DcbQueryItem(resourceTag).And(tenant1)),
            default);

        var conflict = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("conflict", 2), resourceTag, tenant1),
            andCondition,
            CancellationToken);

        Assert.True(conflict.IsConflict);
        Assert.Equal(0, conflict.Count);

        var nonMatchingAndCondition = new AppendCondition(
            new DcbQuery(new DcbQueryItem(resourceTag).And(tenant2)),
            default);

        var second = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("second", 2), resourceTag, tenant2),
            nonMatchingAndCondition,
            CancellationToken);

        Assert.True(second.IsSuccess);
        Assert.Equal(2UL, second[0].Position.Value);

        var orCondition = new AppendCondition(
            new DcbQuery(
                new DcbQueryItem(unrelatedTag),
                new DcbQueryItem(resourceTag).And(tenant2)),
            default);

        var orConflict = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("or-conflict", 3), resourceTag),
            orCondition,
            CancellationToken);

        Assert.True(orConflict.IsConflict);

        var afterCondition = new AppendCondition(
            new DcbQuery(new DcbQueryItem(tenant1)),
            first[0].Position);

        var third = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("third", 3), tenant1),
            afterCondition,
            CancellationToken);

        Assert.True(third.IsSuccess);
        Assert.Equal(3UL, third[0].Position.Value);

        var batchConflictCondition = new AppendCondition(
            new DcbQuery(new DcbQueryItem(tenant1)),
            default);
        var conflictingBatch = new[]
        {
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("batch-a", 4), tenant1),
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("batch-b", 5), tenant1)
        };

        var batchConflict = await host.Store.AppendAsync(conflictingBatch, batchConflictCondition, CancellationToken);

        Assert.True(batchConflict.IsConflict);
        Assert.Equal(0, batchConflict.Count);

        var fourth = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("fourth", 4), unrelatedTag),
            default,
            CancellationToken);

        Assert.True(fourth.IsSuccess);
        Assert.Equal(4UL, fourth[0].Position.Value);
    }

    [Fact]
    public async Task Append_ConcurrentRequestsWithSameCondition_OnlyOneSucceeds()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var tag = NewTag("concurrent");
        var condition = new AppendCondition(new DcbQuery(new DcbQueryItem(tag)), default);

        var tasks = Enumerable.Range(0, 8)
            .Select(i => host.Store.AppendAsync(
                CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload($"event-{i}", i), tag),
                condition,
                CancellationToken))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(static r => r.IsSuccess));
        Assert.Equal(7, results.Count(static r => r.IsConflict));

        var events = await ReadAllAsync(
            host.Store.ReadAsync(new DcbQuery(new DcbQueryItem(tag)), default),
            CancellationToken);

        Assert.Single(events);
    }

    [Fact]
    public async Task ReadWithCheckpoint_WhenStoreEmpty_ReturnsEmptyEventsAndZeroCheckpoint()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);

        var result = await host.Store.ReadWithCheckpointAsync(default, default, CancellationToken);

        Assert.Empty(result.Events);
        Assert.Equal(default, result.Checkpoint);
    }

    [Fact]
    public async Task ReadWithCheckpoint_ReturnsMatchingEventsAndGlobalHead()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var matchingTag = NewTag("chain-copy");
        var otherTag = NewTag("chain-other");

        for (var i = 0; i < 4; i++)
        {
            var tag = i % 2 == 0 ? matchingTag : otherTag;
            var result = await host.Store.AppendAsync(
                CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload($"event-{i}", i + 1), tag),
                default,
                CancellationToken);
            Assert.True(result.IsSuccess);
        }

        var query = new DcbQuery(new DcbQueryItem(IntegrationTestEvents.TestEventType).And(matchingTag));

        var all = await host.Store.ReadWithCheckpointAsync(query, default, CancellationToken);
        Assert.Equal([1UL, 3UL], all.Events.Select(static e => e.Position.Value));
        Assert.Equal([1, 3], all.Events.Select(static e => ((EventStoreTestPayload)e.Event.Payload).Number));
        Assert.Equal(new EventPosition(4), all.Checkpoint);

        var afterFirst = await host.Store.ReadWithCheckpointAsync(query, new EventPosition(1), CancellationToken);
        Assert.Equal([3UL], afterFirst.Events.Select(static e => e.Position.Value));
        Assert.Equal(new EventPosition(4), afterFirst.Checkpoint);

        var noMatch = await host.Store.ReadWithCheckpointAsync(
            new DcbQuery(new DcbQueryItem(NewTag("missing"))),
            default,
            CancellationToken);
        Assert.Empty(noMatch.Events);
        Assert.Equal(new EventPosition(4), noMatch.Checkpoint);

        var afterHead = await host.Store.ReadWithCheckpointAsync(default, new EventPosition(4), CancellationToken);
        Assert.Empty(afterHead.Events);
        Assert.Equal(new EventPosition(4), afterHead.Checkpoint);
    }

    [Fact]
    public async Task Read_SupportsFiltersWildcardsAfterPositionAndBatchPagination()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(
            fixture,
            options => options.BatchSize = 2);
        var sharedTag = NewTag("pagination");
        var otherTag = NewTag("other");

        for (var i = 0; i < 5; i++)
        {
            var result = await host.Store.AppendAsync(
                CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload($"paginated-{i}", i), sharedTag),
                default,
                CancellationToken);
            Assert.True(result.IsSuccess);
        }

        _ = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.OtherEventType, new EventStoreTestPayload("other-type", 100), sharedTag),
            default,
            CancellationToken);
        _ = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("other-tag", 101), otherTag),
            default,
            CancellationToken);

        var typeAndTagQuery = new DcbQuery(
            new DcbQueryItem(IntegrationTestEvents.TestEventType).And(sharedTag));
        var filtered = await ReadAllAsync(host.Store.ReadAsync(typeAndTagQuery, default), CancellationToken);
        Assert.Equal([1UL, 2UL, 3UL, 4UL, 5UL], filtered.Select(static e => e.Position.Value));
        Assert.Equal([0, 1, 2, 3, 4], filtered.Select(static e => ((EventStoreTestPayload)e.Event.Payload).Number));

        var afterSecond = await ReadAllAsync(
            host.Store.ReadAsync(typeAndTagQuery, new EventPosition(2)),
            CancellationToken);
        Assert.Equal([3UL, 4UL, 5UL], afterSecond.Select(static e => e.Position.Value));

        var tagOnly = await ReadAllAsync(
            host.Store.ReadAsync(new DcbQuery(new DcbQueryItem(sharedTag)), default),
            CancellationToken);
        Assert.Equal(6, tagOnly.Count);
        Assert.Contains(tagOnly, static e => e.Event.EventType == IntegrationTestEvents.OtherEventType);

        var typeOnly = await ReadAllAsync(
            host.Store.ReadAsync(new DcbQuery(new DcbQueryItem(IntegrationTestEvents.TestEventType)), default),
            CancellationToken);
        Assert.Equal(6, typeOnly.Count);
        Assert.Contains(typeOnly, e => e.Event.Tags.Contains(otherTag));
    }

    [Fact]
    public async Task Read_WhenEventTypeIsNotMapped_ThrowsEventStoreException()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var unmappedType = new EventType("EventStoreIntegrationUnmappedEvent");

        var appendResult = await host.Store.AppendAsync(
            CreateEvent(unmappedType, new EventStoreTestPayload("unknown", 1)),
            default,
            CancellationToken);
        Assert.True(appendResult.IsSuccess);

        await using var enumerator = host.Store.ReadAsync(default, default).GetAsyncEnumerator(CancellationToken);
        var exception = await Assert.ThrowsAsync<EventStoreException>(async () =>
            _ = await enumerator.MoveNextAsync());

        Assert.Contains("Unknown runtime type", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Read_WhenCancellationRequested_StopsEnumeration()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        _ = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("cancel", 1)),
            default,
            CancellationToken);

        using var cts = new CancellationTokenSource();
        await using var enumerator = host.Store.ReadAsync(default, default).GetAsyncEnumerator(cts.Token);
        await cts.CancelAsync();

        Assert.False(await enumerator.MoveNextAsync());
    }

    [Fact]
    public async Task Read_WithDebugLogger_LogsReadLifecycleAndCancellation()
    {
        using var loggerFactory = new RecordingLoggerFactory();
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture, loggerFactory: loggerFactory);
        _ = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("log", 1)),
            default,
            CancellationToken);

        var events = await ReadAllAsync(host.Store.ReadAsync(default, default), CancellationToken);
        Assert.Single(events);

        using var cts = new CancellationTokenSource();
        await using var enumerator = host.Store.ReadAsync(default, default).GetAsyncEnumerator(cts.Token);
        await cts.CancelAsync();
        Assert.False(await enumerator.MoveNextAsync());

        Assert.Contains(loggerFactory.Messages, static m => m.Contains("Reading events from EventStore", StringComparison.Ordinal));
        Assert.Contains(loggerFactory.Messages, static m => m.Contains("Events were read from EventStore", StringComparison.Ordinal));
        Assert.Contains(loggerFactory.Messages, static m => m.Contains("Reading events from EventStore was canceled", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Read_WhenCanceledWhileWaitingOnDatabaseLock_ReturnsFalse()
    {
        using var loggerFactory = new RecordingLoggerFactory();
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture, loggerFactory: loggerFactory);
        _ = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("locked", 1)),
            default,
            CancellationToken);

        await using var connection = await fixture.AdminDataSource.OpenConnectionAsync(CancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(CancellationToken);
        await using (var lockCommand = connection.CreateCommand())
        {
            lockCommand.Transaction = transaction;
            lockCommand.CommandText = "LOCK TABLE event_store.dcb_events IN ACCESS EXCLUSIVE MODE";
            _ = await lockCommand.ExecuteNonQueryAsync(CancellationToken);
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        await using var enumerator = host.Store.ReadAsync(default, default).GetAsyncEnumerator(cts.Token);
        var moveNextTask = enumerator.MoveNextAsync().AsTask();
        await Task.Delay(200, CancellationToken);

        await cts.CancelAsync();

        Assert.False(await moveNextTask.WaitAsync(TimeSpan.FromSeconds(10), CancellationToken));
        await transaction.RollbackAsync(CancellationToken);
        Assert.Contains(loggerFactory.Messages, static m => m.Contains("Reading events from EventStore was canceled", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Subscribe_ReceivesHistoricalAndLiveMatchingEvents_AndSkipsNonMatching()
    {
        await using var host = await EventStorePostgresTestHost.StartAsync(fixture);
        var sharedTag = NewTag("subscription");
        var query = new DcbQuery(new DcbQueryItem(IntegrationTestEvents.TestEventType).And(sharedTag));

        var historical = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("historical", 1), sharedTag),
            default,
            CancellationToken);
        Assert.True(historical.IsSuccess);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(15));
        await using var enumerator = host.Store.Subscribe(query, default).GetAsyncEnumerator(cts.Token);

        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(historical[0].Position, enumerator.Current.Position);
        Assert.Equal(1, ((EventStoreTestPayload)enumerator.Current.Event.Payload).Number);

        var nextEventTask = enumerator.MoveNextAsync().AsTask();
        await Task.Delay(100, cts.Token);

        _ = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.OtherEventType, new EventStoreTestPayload("not-matching-type", 2), sharedTag),
            default,
            CancellationToken);
        var live = await host.Store.AppendAsync(
            CreateEvent(IntegrationTestEvents.TestEventType, new EventStoreTestPayload("live", 3), sharedTag),
            default,
            CancellationToken);
        Assert.True(live.IsSuccess);

        Assert.True(await nextEventTask.WaitAsync(TimeSpan.FromSeconds(10), cts.Token));
        Assert.Equal(live[0].Position, enumerator.Current.Position);
        Assert.Equal(3, ((EventStoreTestPayload)enumerator.Current.Event.Payload).Number);
    }

    static async Task<List<DcbEventSequenced>> ReadAllAsync(
        IAsyncEnumerable<DcbEventSequenced> source,
        CancellationToken cancellationToken)
    {
        var result = new List<DcbEventSequenced>();

        await foreach (var item in source.WithCancellation(cancellationToken))
        {
            result.Add(item);
        }

        return result;
    }

    static DcbEvent CreateEvent(
        EventType eventType,
        EventStoreTestPayload payload,
        params Tag[] tags) => new()
        {
            EventType = eventType,
            Tags = tags.Length == 0 ? default : Tags.Create(tags),
            Payload = payload
        };

    static Tag NewTag(string prefix) => new($"{prefix}:{Guid.NewGuid():N}");
}
