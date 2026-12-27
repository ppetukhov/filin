#pragma warning disable FILIN203, FILIN204, FILIN205, FILIN206, FILIN207, FILIN208, FILIN401, FILIN402, FILIN403, FILIN404, FILIN501, FILIN502
using Filin.Internal;

namespace Filin.Tests;

public sealed class ChainProjectorProxyTests
{
    static readonly DcbEventSequenced DomainEvent = new(
        new EventPosition(1),
        DateTimeOffset.UnixEpoch,
        new DcbEvent
        {
            EventType = new EventType("ProxyEvent"),
            Payload = "payload"
        });

    [Fact]
    public void ValidDescriptor_ExposesStagesAndInvokesGeneratedHelpers()
    {
        var proxy = ChainProjectorProxy<ValidDescriptor, ProxyCompositeState>.Instance;

        Assert.True(proxy.IsChained);
        Assert.Equal(1, proxy.StageCount);
        Assert.Equal(default, proxy.GetStageQuery(1, default, null));
        var initialState = proxy.ProjectStageInitial(1, DomainEvent);
        var nextState = proxy.ProjectStage(1, initialState, DomainEvent);
        var composed = proxy.ComposeState([nextState]);

        Assert.IsType<ProxyStageState>(initialState);
        Assert.IsType<ProxyStageState>(nextState);
        Assert.NotNull(composed);
        Assert.Equal("updated", composed.Stage?.Value);
        Assert.Null(proxy.ComposeState([null]));
    }

    [Fact]
    public void DescriptorWithoutStages_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<NoStagesDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("no declared chain stages", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithoutGetStageQuery_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<MissingQueryMethodDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("GetStageQuery", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithNonContiguousStages_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<NonContiguousStageDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("non-contiguous", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithUnknownTagStage_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<UnknownTagStageDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("unknown stage", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithInvalidFromStage_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<InvalidFromStageDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("invalid FromStage", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithNonProjectorStage_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<NonProjectorStageDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("does not implement IProjector", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithMissingStateProperty_Throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => ChainProjectorProxy<MissingStatePropertyDescriptor, ProxyCompositeState>.Instance);

        Assert.Contains("does not expose a public instance property", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptorWithThrowingProjector_RethrowsInnerException()
    {
        var proxy = ChainProjectorProxy<ThrowingDescriptor, ProxyCompositeState>.Instance;

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.ProjectStageInitial(1, DomainEvent));

        Assert.Equal("project failed", exception.Message);
    }

    [Fact]
    public void ComposeState_WithWrongStageCount_Throws()
    {
        var proxy = ChainProjectorProxy<ValidDescriptor, ProxyCompositeState>.Instance;

        _ = Assert.Throws<ArgumentException>(() => proxy.ComposeState([]));
    }

    [Fact]
    public void GetStage_WithUnknownStage_Throws()
    {
        var proxy = ChainProjectorProxy<ValidDescriptor, ProxyCompositeState>.Instance;

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => proxy.ProjectStageInitial(2, DomainEvent));
    }
}

abstract class ProxyDescriptorBase : IProjector<ProxyCompositeState>
{
    public static ProjectorId ProjectorId => new("ProxyDescriptor");

    public static bool InMemoryOnly => true;

    public static DcbQuery GetQuery(Tags tags) => default;

    public static ProjectionId GetProjectionId(Tags tags) => default;

    public static ProxyCompositeState Project(DcbEventSequenced domainEvent) => new();

    public static ProxyCompositeState Project(DcbEventSequenced domainEvent, ProxyCompositeState state) => state;
}

sealed class ProxyStageState
{
    public string? Value { get; init; }
}

sealed class ProxyCompositeState
{
    public ProxyStageState? Stage { get; init; }
}

sealed class ProxyStageProjector : IProjector<ProxyStageState>
{
    public static ProjectorId ProjectorId => new("ProxyStage");

    public static bool InMemoryOnly => true;

    public static DcbQuery GetQuery(Tags tags) => default;

    public static ProjectionId GetProjectionId(Tags tags) => default;

    public static ProxyStageState Project(DcbEventSequenced domainEvent) => new() { Value = "initial" };

    public static ProxyStageState Project(DcbEventSequenced domainEvent, ProxyStageState state) => new() { Value = "updated" };
}

sealed class ThrowingProxyStageProjector : IProjector<ProxyStageState>
{
    public static ProjectorId ProjectorId => new("ThrowingProxyStage");

    public static bool InMemoryOnly => true;

    public static DcbQuery GetQuery(Tags tags) => default;

    public static ProjectionId GetProjectionId(Tags tags) => default;

    public static ProxyStageState Project(DcbEventSequenced domainEvent) => throw new InvalidOperationException("project failed");

    public static ProxyStageState Project(DcbEventSequenced domainEvent, ProxyStageState state) => throw new InvalidOperationException("project failed");
}

[ChainStage(1, typeof(ProxyStageProjector), nameof(ProxyCompositeState.Stage))]
[ChainStageTag(1, "stage")]
sealed class ValidDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

sealed class NoStagesDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

sealed class MissingQueryMethodDescriptor : ProxyDescriptorBase;

[ChainStage(2, typeof(ProxyStageProjector), nameof(ProxyCompositeState.Stage))]
sealed class NonContiguousStageDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

[ChainStage(1, typeof(ProxyStageProjector), nameof(ProxyCompositeState.Stage))]
[ChainStageTag(2, "stage")]
sealed class UnknownTagStageDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

[ChainStage(1, typeof(ProxyStageProjector), nameof(ProxyCompositeState.Stage))]
[ChainStageTag(1, "stage", FromStage = 2)]
sealed class InvalidFromStageDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

[ChainStage(1, typeof(string), nameof(ProxyCompositeState.Stage))]
sealed class NonProjectorStageDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

[ChainStage(1, typeof(ProxyStageProjector), "Missing")]
sealed class MissingStatePropertyDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}

[ChainStage(1, typeof(ThrowingProxyStageProjector), nameof(ProxyCompositeState.Stage))]
sealed class ThrowingDescriptor : ProxyDescriptorBase
{
    public static DcbQuery GetStageQuery(int stage, Tags commandTags, ProxyCompositeState? state) => default;
}
