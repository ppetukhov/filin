using System.Threading.Tasks.Dataflow;

using Filin.Internal;
using Filin.Storage;

using Microsoft.Extensions.Logging.Abstractions;

namespace Filin.Tests;

public class GeneratedChainRuntimeTests
{
    [Fact]
    public async Task LoadState_GeneratedChainDescriptor_LoadsCompositeStateThroughProxyReflection()
    {
        var store = new StubEventStore(
        [
            CreateEvent(1, "ChainRuntimeCopyLent", "copy:c1", new ChainRuntimeCopyLent("m1")),
            CreateEvent(2, "ChainRuntimeMemberSuspended", "member:m1", new ChainRuntimeMemberSuspended("m1"))
        ]);
        var projector = new ProjectorProxy<ChainRuntimeLoanProjector, ChainRuntimeLoanState>();
        var chainProxy = Assert.IsAssignableFrom<IChainProjectorProxy<ChainRuntimeLoanState>>(projector);
        Assert.True(chainProxy.IsChained);
        Assert.Equal(2, chainProxy.StageCount);

        using var saveBlock = new SaveProjectionBlock(NullLoggerFactory.Instance, null, null);
        using var manager = new StateManager<ChainRuntimeLoanState>(
            store,
            new StubAppendEventsBlock(),
            projector,
            new LRUCache<ProjectionId, Task<Projection?>>(10, TimeSpan.FromMinutes(1)),
            saveBlock,
            null);

        var request = new ChainRuntimeLoadRequest();
        using var link = manager.LoadStateBlock.LinkTo(new ActionBlock<LoadStateResponse<ChainRuntimeLoanState>>(request.SetResponse));
        Assert.True(manager.LoadStateBlock.Post(request));
        var response = await request.ResponseTask.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Null(request.Exception);
        Assert.False(response.IsChainConflict);
        Assert.NotNull(response.State);
        Assert.Equal("m1", response.State.Copy?.BorrowerId);
        Assert.True(response.State.Member?.IsSuspended);
        Assert.Equal(new EventPosition(2), response.HighWatermark);
        Assert.Equal(new EventPosition(2), response.Metadata.Position);
    }

    static DcbEventSequenced CreateEvent(ulong position, string eventType, string tag, object payload) =>
        new(
            new EventPosition(position),
            DateTimeOffset.UnixEpoch.AddSeconds(position),
            new DcbEvent
            {
                EventType = new EventType(eventType),
                Tags = new Tags(new Tag[] { new Tag(tag) }),
                Payload = payload
            });

    sealed class ChainRuntimeLoadRequest : LoadStateRequest<ChainRuntimeLoanState>
    {
        readonly TaskCompletionSource<LoadStateResponse<ChainRuntimeLoanState>> _response = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ChainRuntimeLoadRequest()
            : base(new ProjectionId(new ProjectorId("ChainRuntimeLoanProjector"), new IdSpan("copy:c1")), default)
        {
        }

        public override Tags Tags => new(new Tag[] { new Tag("copy:c1") });

        public override bool CheckChainConflicts => true;

        public override CancellationToken CancellationToken => TestContext.Current.CancellationToken;

        public Exception? Exception { get; private set; }

        public Task<LoadStateResponse<ChainRuntimeLoanState>> ResponseTask => _response.Task;

        public void SetResponse(LoadStateResponse<ChainRuntimeLoanState> response) => _ = _response.TrySetResult(response);

        public override bool TrySetCanceled(CancellationToken cancellationToken) => true;

        public override bool TrySetException(Exception exception)
        {
            Exception = exception;
            return true;
        }
    }
}

[EventType("ChainRuntimeCopyLent")]
sealed record ChainRuntimeCopyLent([EventTag("copy")] string BorrowerId);

[EventType("ChainRuntimeMemberSuspended")]
sealed record ChainRuntimeMemberSuspended([EventTag("member")] string MemberId);

sealed record ChainRuntimeCopyState
{
    public string? BorrowerId { get; init; }
}

sealed record ChainRuntimeMemberState
{
    public bool IsSuspended { get; init; }
}

sealed record ChainRuntimeLoanState
{
    public ChainRuntimeCopyState? Copy { get; init; }
    public ChainRuntimeMemberState? Member { get; init; }
}

[Projector("ChainRuntimeCopyStateProjector")]
[QueryEventTypes("ChainRuntimeCopyLent")]
[QueryTagParameters("copy")]
sealed partial class ChainRuntimeCopyStateProjector : IProjector<ChainRuntimeCopyState>
{
    public static ChainRuntimeCopyState Project(DcbEventSequenced domainEvent) =>
        new() { BorrowerId = ((ChainRuntimeCopyLent)domainEvent.Event.Payload).BorrowerId };

    public static ChainRuntimeCopyState Project(DcbEventSequenced domainEvent, ChainRuntimeCopyState state) =>
        state with { BorrowerId = ((ChainRuntimeCopyLent)domainEvent.Event.Payload).BorrowerId };
}

[Projector("ChainRuntimeMemberStateProjector")]
[QueryEventTypes("ChainRuntimeMemberSuspended")]
[QueryTagParameters("member")]
sealed partial class ChainRuntimeMemberStateProjector : IProjector<ChainRuntimeMemberState>
{
    public static ChainRuntimeMemberState Project(DcbEventSequenced domainEvent) => new() { IsSuspended = true };

    public static ChainRuntimeMemberState Project(DcbEventSequenced domainEvent, ChainRuntimeMemberState state) =>
        state with { IsSuspended = true };
}

[ChainedProjector("ChainRuntimeLoanProjector")]
[ChainStage(1, typeof(ChainRuntimeCopyStateProjector), nameof(ChainRuntimeLoanState.Copy))]
[ChainStageTag(1, "copy")]
[ChainStage(2, typeof(ChainRuntimeMemberStateProjector), nameof(ChainRuntimeLoanState.Member))]
[ChainStageTag(2, "member", FromStage = 1, FromState = nameof(ChainRuntimeCopyState.BorrowerId))]
sealed partial class ChainRuntimeLoanProjector : IChainedProjector<ChainRuntimeLoanState>;
