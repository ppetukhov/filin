using System.Threading.Channels;
using System.Threading.Tasks.Dataflow;

using Filin.Configuration;
using Filin.EventStore.Postgres.Internal;
using Filin.EventStore.Postgres.Tests.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class EventStoreTests : IDisposable
{
    readonly NpgsqlDataSource _dataSource;
    readonly Mock<IAppendEventsBlock> _block = new();
    readonly Channel<EventStreamMessage> _channel = Channel.CreateUnbounded<EventStreamMessage>();
    readonly Filin.EventStore.Postgres.EventStore _store;

    public EventStoreTests()
    {
        _dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");

        var linkDisposable = new Mock<IDisposable>();
        _ = _block
            .Setup(b => b.LinkTo(
                It.IsAny<ITargetBlock<AppendEventsResponse>>(),
                It.IsAny<DataflowLinkOptions>()))
            .Returns(linkDisposable.Object);

        var options = Options.Create(new EventStorePostgresOptions
        {
            Backoff = new EventStorePostgresBackoff(),
            StorageSerializer = new TestStorageSerializer(),
            DataSource = _dataSource,
            EventTypes =
            {
                [TestEventType] = typeof(string)
            }
        });

        _store = new Filin.EventStore.Postgres.EventStore(
            new PgCommandFactory(_dataSource, options.Value.StorageSerializer),
            _block.Object,
            _channel.Writer,
            NullLoggerFactory.Instance,
            options);
    }

    static EventType TestEventType => new("EventStoreTestEvent");

    [Fact]
    public async Task AppendAsync_WhenEventNull_Throws()
    {
        _ = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _store.AppendAsync((DcbEvent)null!, default, CancellationToken.None));
    }

    [Fact]
    public async Task AppendAsync_WhenCollectionNull_Throws()
    {
        _ = await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _store.AppendAsync((IEnumerable<DcbEvent>)null!, default, CancellationToken.None));
    }

    [Fact]
    public async Task AppendAsync_WhenCollectionEmpty_ReturnsEmptyWithoutPosting()
    {
        var result = await _store.AppendAsync([], default, CancellationToken.None);

        Assert.Equal(AppendResult.Empty, result);
        VerifyNoPost();
    }

    [Fact]
    public void AppendAsync_WhenSingleEvent_PostsSingleRequest()
    {
        AppendEventRequest? captured = null;
        SetupSingleAccepted(request => captured = request);

        var dcbEvent = CreateEvent();
        _ = _store.AppendAsync(dcbEvent, default, CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Same(dcbEvent, captured.Value.Event);
        Assert.Equal(CancellationToken.None, captured.Value.Context.CancellationToken);
    }

    [Fact]
    public void AppendAsync_WhenCollectionHasSingleEvent_PostsSingleRequest()
    {
        AppendEventRequest? captured = null;
        SetupSingleAccepted(request => captured = request);

        var dcbEvent = CreateEvent();
        List<DcbEvent> events = [dcbEvent];
        _ = _store.AppendAsync(events, default, CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Same(dcbEvent, captured.Value.Event);
    }

    [Fact]
    public void AppendAsync_WhenCollectionHasMultipleEvents_PostsBatchRequest()
    {
        AppendEventsRequest? captured = null;
        SetupBatchAccepted(request => captured = request);

        List<DcbEvent> events = [CreateEvent(), CreateEvent()];
        _ = _store.AppendAsync(events, default, CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Equal(2, captured.Value.Events.Count);
        Assert.Same(events, captured.Value.Events);
    }

    [Fact]
    public void AppendAsync_WhenEnumerableIsNotCollection_MaterializesOnce()
    {
        AppendEventsRequest? captured = null;
        SetupBatchAccepted(request => captured = request);

        var enumerations = 0;
        IEnumerable<DcbEvent> Events()
        {
            enumerations++;
            yield return CreateEvent();
            yield return CreateEvent();
        }

        _ = _store.AppendAsync(Events(), default, CancellationToken.None);

        Assert.NotNull(captured);
        Assert.Equal(1, enumerations);
        Assert.Equal(2, captured.Value.Events.Count);
    }

    [Fact]
    public void ReadAsync_WhenTokenCanceledBeforeEnumeration_Throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var enumerable = _store.ReadAsync(default, default);

        _ = Assert.Throws<OperationCanceledException>(() => enumerable.GetAsyncEnumerator(cts.Token));
    }

    [Fact]
    public async Task ReadWithCheckpointAsync_WhenTokenCanceledBeforeExecution_Throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        _ = await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _store.ReadWithCheckpointAsync(default, default, cts.Token));
    }

    [Fact]
    public async Task ReadWithCheckpointAsync_WhenTokenCanceled_DoesNotCaptureSynchronously()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var task = _store.ReadWithCheckpointAsync(default, default, cts.Token);

        Assert.True(task.IsCanceled || task.IsFaulted);
        _ = await Assert.ThrowsAsync<OperationCanceledException>(() => task);
    }

    [Fact]
    public void Subscribe_WhenTokenCanceledBeforeEnumeration_Throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var enumerable = _store.Subscribe(default);

        _ = Assert.Throws<OperationCanceledException>(() => enumerable.GetAsyncEnumerator(cts.Token));
    }

    [Fact]
    public void Subscribe_WithAfterPosition_WhenTokenCanceledBeforeEnumeration_Throws()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var enumerable = _store.Subscribe(default, new EventPosition(5));

        _ = Assert.Throws<OperationCanceledException>(() => enumerable.GetAsyncEnumerator(cts.Token));
    }

    public void Dispose()
    {
        _store.Dispose();
        _dataSource.Dispose();
        _channel.Writer.TryComplete();
    }

    static DcbEvent CreateEvent() => new()
    {
        EventType = TestEventType,
        Tags = Tags.Create([new Tag("test:1")]),
        Payload = "payload"
    };

    void SetupSingleAccepted(Action<AppendEventRequest> onOffer)
    {
        _ = _block
            .Setup(b => b.OfferMessage(
                It.IsAny<DataflowMessageHeader>(),
                It.IsAny<AppendEventRequest>(),
                It.IsAny<ISourceBlock<AppendEventRequest>>(),
                It.IsAny<bool>()))
            .Callback<DataflowMessageHeader, AppendEventRequest, ISourceBlock<AppendEventRequest>?, bool>(
                (_, request, _, _) => onOffer(request))
            .Returns(DataflowMessageStatus.Accepted);
    }

    void SetupBatchAccepted(Action<AppendEventsRequest> onOffer)
    {
        _ = _block
            .Setup(b => b.OfferMessage(
                It.IsAny<DataflowMessageHeader>(),
                It.IsAny<AppendEventsRequest>(),
                It.IsAny<ISourceBlock<AppendEventsRequest>>(),
                It.IsAny<bool>()))
            .Callback<DataflowMessageHeader, AppendEventsRequest, ISourceBlock<AppendEventsRequest>?, bool>(
                (_, request, _, _) => onOffer(request))
            .Returns(DataflowMessageStatus.Accepted);
    }

    void VerifyNoPost()
    {
        _block.Verify(
            b => b.OfferMessage(
                It.IsAny<DataflowMessageHeader>(),
                It.IsAny<AppendEventRequest>(),
                It.IsAny<ISourceBlock<AppendEventRequest>>(),
                It.IsAny<bool>()),
            Times.Never);
        _block.Verify(
            b => b.OfferMessage(
                It.IsAny<DataflowMessageHeader>(),
                It.IsAny<AppendEventsRequest>(),
                It.IsAny<ISourceBlock<AppendEventsRequest>>(),
                It.IsAny<bool>()),
            Times.Never);
    }
}
