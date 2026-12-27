using System.Data.Common;
using System.Threading.Channels;
using System.Threading.Tasks.Dataflow;

using Filin.Configuration;
using Filin.EventStore.Postgres.Internal;
using Filin.EventStore.Postgres.Tests.Internal;
using Filin.Storage;
using Filin.Storage.DataFlow;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using Npgsql;

using Xunit;

namespace Filin.EventStore.Postgres.Tests;

public sealed class ReadWithCheckpointEventStoreTests : IDisposable
{
    static readonly EventType TestEventType = new("CheckpointStoreEvent");

    readonly NpgsqlDataSource _dataSource = NpgsqlDataSource.Create("Host=localhost;Database=test");
    readonly EventStorePostgresOptions _options;

    public ReadWithCheckpointEventStoreTests()
    {
        _options = new EventStorePostgresOptions
        {
            Backoff = new EventStorePostgresBackoff(),
            StorageSerializer = new TestStorageSerializer(),
            DataSource = _dataSource,
            EventTypes =
            {
                [TestEventType] = typeof(object)
            }
        };
    }

    [Fact]
    public async Task ReadWithCheckpointAsync_WhenReaderHasRows_ReturnsEventsAndCheckpoint()
    {
        var loggerFactory = CreateLoggerFactory(debugEnabled: false);
        var command = CreateCommand(new TestCheckpointDbDataReader(
            new TestCheckpointRow
            {
                Position = 4,
                EventTypeHash = (int)TestEventType.Hash,
                EventType = TestEventType.Value,
                TagHashes = [],
                Tags = [],
                Payload = "{}"u8.ToArray(),
                Checkpoint = 9
            }));
        using var store = CreateStore(command, loggerFactory);

        var result = await store.ReadWithCheckpointAsync(default, new EventPosition(2), TestContext.Current.CancellationToken);

        Assert.Equal(new EventPosition(9), result.Checkpoint);
        var @event = Assert.Single(result.Events);
        Assert.Equal(new EventPosition(4), @event.Position);
        Assert.Equal(TestEventType, @event.Event.EventType);
    }

    [Fact]
    public async Task ReadWithCheckpointAsync_WhenDebugLoggingEnabled_LogsReadProgress()
    {
        var loggerFactory = CreateLoggerFactory(debugEnabled: true);
        var command = CreateCommand(new TestCheckpointDbDataReader());
        using var store = CreateStore(command, loggerFactory);

        var result = await store.ReadWithCheckpointAsync(default, default, TestContext.Current.CancellationToken);

        Assert.Empty(result.Events);
        Assert.Equal(default, result.Checkpoint);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReadWithCheckpointAsync_WhenReaderCanceled_ThrowsOperationCanceled(bool debugEnabled)
    {
        var loggerFactory = CreateLoggerFactory(debugEnabled);
        var command = CreateCommand(new OperationCanceledException());
        using var store = CreateStore(command, loggerFactory);

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            store.ReadWithCheckpointAsync(default, default, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ReadWithCheckpointAsync_WhenCommandFails_ThrowsEventStoreException()
    {
        var loggerFactory = CreateLoggerFactory(debugEnabled: false);
        var command = CreateCommand(new InvalidOperationException("boom"));
        using var store = CreateStore(command, loggerFactory);

        var exception = await Assert.ThrowsAsync<EventStoreException>(() =>
            store.ReadWithCheckpointAsync(default, default, TestContext.Current.CancellationToken));

        Assert.Equal("boom", exception.Message);
    }

    public void Dispose() => _dataSource.Dispose();

    EventStore CreateStore(DbCommand command, ILoggerFactory loggerFactory)
    {
        var factory = new TestCheckpointCommandFactory(_dataSource, _options.StorageSerializer, command);
        var block = new Mock<IAppendEventsBlock>();
        var linkDisposable = new Mock<IDisposable>();
        _ = block
            .Setup(b => b.LinkTo(
                It.IsAny<ITargetBlock<AppendEventsResponse>>(),
                It.IsAny<DataflowLinkOptions>()))
            .Returns(linkDisposable.Object);
        var channel = Channel.CreateUnbounded<EventStreamMessage>();

        return new EventStore(
            factory,
            block.Object,
            channel.Writer,
            loggerFactory,
            Options.Create(_options));
    }

    static DbCommand CreateCommand(DbDataReader reader) =>
        new TestCheckpointDbCommand(_ => Task.FromResult(reader));

    static DbCommand CreateCommand(Exception exception) =>
        new TestCheckpointDbCommand(_ => Task.FromException<DbDataReader>(exception));

    static ILoggerFactory CreateLoggerFactory(bool debugEnabled)
    {
        if (!debugEnabled)
        {
            return NullLoggerFactory.Instance;
        }

        var logger = new Mock<ILogger>();
        _ = logger.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);
        var loggerFactory = new Mock<ILoggerFactory>();
        _ = loggerFactory.Setup(f => f.CreateLogger(It.IsAny<string>())).Returns(logger.Object);
        return loggerFactory.Object;
    }

    sealed class TestCheckpointCommandFactory(
        NpgsqlDataSource dataSource,
        IStorageSerializer serializer,
        DbCommand command) : PgCommandFactory(dataSource, serializer)
    {
        internal override DbCommand CreateReadEventsWithCheckpointCommand(EventPosition afterPosition, DcbQuery query) => command;
    }
}
