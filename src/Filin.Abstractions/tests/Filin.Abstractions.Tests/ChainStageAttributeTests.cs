using System.Reflection;

using Filin;

namespace Filin.Abstractions.Tests;

public sealed class ChainStageAttributeTests
{
    [Fact]
    public void Constructor_SetsProperties()
    {
        var attribute = new ChainStageAttribute(2, typeof(string), "Member");

        Assert.Equal(2, attribute.Stage);
        Assert.Equal(typeof(string), attribute.ProjectorType);
        Assert.Equal("Member", attribute.StateProperty);
    }

    [Fact]
    public void AttributeUsage_AllowsMultipleClassesAndStructsOnly()
    {
        var usage = Assert.IsType<AttributeUsageAttribute>(
            typeof(ChainStageAttribute).GetCustomAttribute<AttributeUsageAttribute>());

        Assert.Equal(AttributeTargets.Class | AttributeTargets.Struct, usage.ValidOn);
        Assert.False(usage.Inherited);
        Assert.True(usage.AllowMultiple);
    }
}
