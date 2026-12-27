using System.Reflection;

using Filin;
using Filin.Storage;

namespace Filin.Abstractions.Tests;

public sealed class ChainedReadContractsTests
{
    [Fact]
    public void IChainedProjector_InheritsIProjectorAndDeclaresNoExtraMembers()
    {
        var chainedProjector = typeof(IChainedProjector<>);

        Assert.Contains(
            chainedProjector.GetInterfaces(),
            @interface => @interface.IsGenericType && @interface.GetGenericTypeDefinition() == typeof(IProjector<>));
        Assert.Empty(chainedProjector.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly));
    }

    [Fact]
    public void IEventStore_DeclaresReadWithCheckpointAsyncWithExpectedSignature()
    {
        var method = typeof(IEventStore).GetMethod(nameof(IEventStore.ReadWithCheckpointAsync));

        Assert.NotNull(method);
        Assert.Equal(typeof(Task<ReadResult>), method.ReturnType);

        var parameters = method.GetParameters();

        Assert.Collection(
            parameters,
            query =>
            {
                Assert.Equal("query", query.Name);
                Assert.Equal(typeof(DcbQuery), query.ParameterType);
            },
            after =>
            {
                Assert.Equal("after", after.Name);
                Assert.Equal(typeof(EventPosition), after.ParameterType);
            },
            cancellationToken =>
            {
                Assert.Equal("cancellationToken", cancellationToken.Name);
                Assert.Equal(typeof(CancellationToken), cancellationToken.ParameterType);
            });
    }
}
