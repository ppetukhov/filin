using System.Threading.Tasks.Dataflow;

using Filin.Internal;
using Filin.Storage;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests;

public class SaveProjectionBlockTests
{
    [Fact]
    public async Task Send_TenProjections_ShouldSaveBatch()
    {
        var store = new StubProjectionStore();
        var timeProvider = new ManualTimeProvider();
        using var block = new SaveProjectionBlock(NullLoggerFactory.Instance, store, timeProvider);

        for (var i = 0; i < 10; i++)
        {
            _ = await block.SendAsync(NewProjection(i), TestContext.Current.CancellationToken);
        }

        await TestWait.UntilAsync(() => store.SavedBatches.Count == 1);

        var batch = Assert.Single(store.SavedBatches);
        Assert.Equal(10, batch.Length);
        Assert.Empty(store.SavedSingle);
    }

    [Fact]
    public async Task Send_SingleProjectionAndFireTimer_ShouldSaveSingleProjection()
    {
        var store = new StubProjectionStore();
        var timeProvider = new ManualTimeProvider();
        using var block = new SaveProjectionBlock(NullLoggerFactory.Instance, store, timeProvider);
        var projection = NewProjection(1);

        _ = await block.SendAsync(projection, TestContext.Current.CancellationToken);
        Assert.Empty(store.SavedSingle);
        Assert.Empty(store.SavedBatches);

        timeProvider.FireTimers();

        await TestWait.UntilAsync(() => store.SavedSingle.Count == 1);
        Assert.Equal(projection, Assert.Single(store.SavedSingle));
        Assert.Empty(store.SavedBatches);
    }

    [Fact]
    public async Task Complete_WithPartialBatch_ShouldFlushBatch()
    {
        var store = new StubProjectionStore();
        using var block = new SaveProjectionBlock(NullLoggerFactory.Instance, store, new ManualTimeProvider());

        _ = await block.SendAsync(NewProjection(1), TestContext.Current.CancellationToken);
        _ = await block.SendAsync(NewProjection(2), TestContext.Current.CancellationToken);

        ((IDataflowBlock)block).Complete();

        await TestWait.UntilAsync(() => store.SavedBatches.Count == 1);
        Assert.Equal(2, Assert.Single(store.SavedBatches).Length);
        Assert.Empty(store.SavedSingle);
    }

    [Fact]
    public async Task SaveBatch_WhenStoreThrows_ShouldLogAndContinueProcessing()
    {
        var store = new StubProjectionStore
        {
            SaveException = new InvalidOperationException("save failed")
        };
        using var loggerFactory = new TestLoggerFactory();
        var timeProvider = new ManualTimeProvider();
        using var block = new SaveProjectionBlock(loggerFactory, store, timeProvider);

        _ = await block.SendAsync(NewProjection(1), TestContext.Current.CancellationToken);
        timeProvider.FireTimers();

        await TestWait.UntilAsync(() => store.SavedSingle.Count == 1);
        await TestWait.UntilAsync(() => loggerFactory.Entries.Count == 1);

        var logEntry = Assert.Single(loggerFactory.Entries);
        Assert.Equal(LogLevel.Error, logEntry.Level);
        Assert.Equal("Failed to save batch projections", logEntry.Message);
        Assert.IsType<InvalidOperationException>(logEntry.Exception);

        store.SaveException = null;
        _ = await block.SendAsync(NewProjection(2), TestContext.Current.CancellationToken);
        timeProvider.FireTimers();

        await TestWait.UntilAsync(() => store.SavedSingle.Count == 2);
    }

    [Fact]
    public async Task Send_WithoutProjectionStore_ShouldBeNoOp()
    {
        using var block = new SaveProjectionBlock(NullLoggerFactory.Instance, projectionStore: null, timeProvider: new ManualTimeProvider());

        var accepted = await block.SendAsync(NewProjection(1), TestContext.Current.CancellationToken);

        Assert.True(accepted);
    }

    [Fact]
    public void Dispose_MultipleCalls_ShouldBeIdempotent()
    {
        var block = new SaveProjectionBlock(NullLoggerFactory.Instance, new StubProjectionStore(), new ManualTimeProvider());

        block.Dispose();
        block.Dispose();
    }

    [Fact]
    public void OfferMessage_WhenDisposed_ShouldThrowObjectDisposedException()
    {
        var block = new SaveProjectionBlock(NullLoggerFactory.Instance, new StubProjectionStore(), new ManualTimeProvider());
        block.Dispose();
        var header = new DataflowMessageHeader(1);
        var projection = NewProjection(1);

        _ = Assert.Throws<ObjectDisposedException>(() =>
            ((ITargetBlock<Projection>)block).OfferMessage(header, projection, source: null, consumeToAccept: false));
    }

    [Fact]
    public async Task PropagatedCompletion_AfterDispose_ShouldBeIgnored()
    {
        var block = new SaveProjectionBlock(NullLoggerFactory.Instance, new StubProjectionStore(), new ManualTimeProvider());
        var source = new BufferBlock<Projection>();
        using var link = source.LinkTo(block, new DataflowLinkOptions { PropagateCompletion = true });
        block.Dispose();

        source.Complete();
        await source.Completion;
        var exception = Record.Exception(() =>
        {
            ((IDataflowBlock)block).Complete();
            ((IDataflowBlock)block).Fault(new InvalidOperationException());
        });

        Assert.Null(exception);
    }

    [Fact]
    public async Task Dispose_ConcurrentCalls_ShouldBeIdempotent()
    {
        var block = new SaveProjectionBlock(NullLoggerFactory.Instance, new StubProjectionStore(), new ManualTimeProvider());

        await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(block.Dispose)));
    }

    static Projection NewProjection(int index) => new()
    {
        Id = new ProjectionId(new ProjectorId("TestProjector"), new IdSpan($"key-{index}")),
        Position = new EventPosition((ulong)index),
        Timestamp = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
        Payload = $"payload-{index}"
    };
}
