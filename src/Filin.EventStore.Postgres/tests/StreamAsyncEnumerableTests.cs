using System.Threading.Channels;

using Filin.Configuration;
using Filin.EventStore.Postgres.Internal;
using Filin.EventStore.Postgres.Tests.Internal;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class StreamAsyncEnumerableTests : IDisposable
{
    readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");

    [Fact]
    public async Task GetAsyncEnumerator_SendsSubscribeCommand_AndDisposeSendsUnsubscribe()
    {
        var channel = Channel.CreateUnbounded<EventStreamMessage>();
        var after = new EventPosition(15);
        var sut = CreateEnumerable(channel.Writer, after: 15);

        var enumerator = sut.GetAsyncEnumerator(TestContext.Current.CancellationToken);
        await using (enumerator)
        {
            Assert.Equal(after, enumerator.Current.Position);

            Assert.True(channel.Reader.TryRead(out var subscribeMessage));
            var subscribe = Assert.IsType<SubscribeCommand>(subscribeMessage.Command);
            Assert.True(subscribe.Subscriber.TryGetTarget(out var subscribeTarget));
            Assert.Same(enumerator, subscribeTarget);
        }

        Assert.True(channel.Reader.TryRead(out var unsubscribeMessage));
        var unsubscribe = Assert.IsType<UnsubscribeCommand>(unsubscribeMessage.Command);
        Assert.True(unsubscribe.Subscriber.TryGetTarget(out var unsubscribeTarget));
        Assert.Same(enumerator, unsubscribeTarget);
        Assert.False(channel.Reader.TryPeek(out _));
    }

    [Fact]
    public void GetAsyncEnumerator_WhenTokenCanceled_ThrowsAndDoesNotSubscribe()
    {
        var channel = Channel.CreateUnbounded<EventStreamMessage>();
        var sut = CreateEnumerable(channel.Writer);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _ = Assert.Throws<OperationCanceledException>(() => sut.GetAsyncEnumerator(cts.Token));

        Assert.False(channel.Reader.TryPeek(out _));
    }

    [Fact]
    public async Task GetAsyncEnumerator_UsesStorageEnumerableBeforeLiveChannel()
    {
        var channel = Channel.CreateUnbounded<EventStreamMessage>();
        var historical = CreateEvent(11);
        var live = CreateEvent(12);
        await using var storage = new TestAsyncEnumerator([historical]);
        var sut = CreateEnumerable(channel.Writer, new TestAsyncEnumerable(storage), after: 10);

        await using var enumerator = sut.GetAsyncEnumerator(TestContext.Current.CancellationToken);

        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(historical, enumerator.Current);
        Assert.False(storage.IsDisposed);

        await ((IDcbEventStream)enumerator).AddUnsafe(live);

        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(live, enumerator.Current);
        Assert.True(storage.IsDisposed);
    }

    [Fact]
    public async Task GetAsyncEnumerator_WhenStorageNull_ReadsOnlyChannelAndCancellationStops()
    {
        var channel = Channel.CreateUnbounded<EventStreamMessage>();
        using var cts = new CancellationTokenSource();
        var sut = CreateEnumerable(channel.Writer);
        await using var enumerator = sut.GetAsyncEnumerator(cts.Token);

        await ((IDcbEventStream)enumerator).AddUnsafe(CreateEvent(5));
        Assert.True(await enumerator.MoveNextAsync());
        Assert.Equal(5UL, enumerator.Current.Position.Value);

        var waitingMoveNext = enumerator.MoveNextAsync().AsTask();
        await cts.CancelAsync();

        Assert.False(await waitingMoveNext.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    public void Dispose() => _dataSource.Dispose();

    EventStore.StreamAsyncEnumerable CreateEnumerable(
        ChannelWriter<EventStreamMessage> writer,
        IAsyncEnumerable<DcbEventSequenced>? storage = null,
        ulong after = 0)
    {
        var options = Options.Create(new EventStorePostgresOptions
        {
            Backoff = new EventStorePostgresBackoff(),
            StorageSerializer = new TestStorageSerializer(),
            DataSource = _dataSource,
            EventTypes = { [new EventType("StreamTestEvent")] = typeof(string) }
        });

        return new EventStore.StreamAsyncEnumerable(
            writer,
            new DcbQuery(new DcbQueryItem(new EventType("StreamTestEvent"))),
            new EventPosition(after),
            options,
            NullLogger.Instance,
            storage);
    }

    static DcbEventSequenced CreateEvent(ulong position) => new(
        new EventPosition(position),
        DateTimeOffset.UtcNow,
        new DcbEvent
        {
            EventType = new EventType("StreamTestEvent"),
            Payload = "payload"
        });

    sealed class TestAsyncEnumerable(IAsyncEnumerator<DcbEventSequenced> enumerator) : IAsyncEnumerable<DcbEventSequenced>
    {
        public IAsyncEnumerator<DcbEventSequenced> GetAsyncEnumerator(CancellationToken cancellationToken = default) => enumerator;
    }
}
