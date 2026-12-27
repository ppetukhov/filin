using System.Reflection;

using Filin;

namespace Filin.Abstractions.Tests;

public sealed class ChainStageTagAttributeTests
{
    [Fact]
    public void Constructor_SetsRequiredPropertiesAndDefaultsOptionalOnes()
    {
        var attribute = new ChainStageTagAttribute(1, "copy");

        Assert.Equal(1, attribute.Stage);
        Assert.Equal("copy", attribute.TagParameter);
        Assert.Equal(0, attribute.FromStage);
        Assert.Null(attribute.FromState);
        Assert.Null(attribute.From);
    }

    [Fact]
    public void OptionalProperties_CanBeSet()
    {
        var attribute = new ChainStageTagAttribute(2, "member")
        {
            FromStage = 1,
            FromState = "BorrowerId",
            From = "memberId",
        };

        Assert.Equal(2, attribute.Stage);
        Assert.Equal("member", attribute.TagParameter);
        Assert.Equal(1, attribute.FromStage);
        Assert.Equal("BorrowerId", attribute.FromState);
        Assert.Equal("memberId", attribute.From);
    }

    [Fact]
    public void AttributeUsage_AllowsMultipleClassesAndStructsOnly()
    {
        var usage = Assert.IsType<AttributeUsageAttribute>(
            typeof(ChainStageTagAttribute).GetCustomAttribute<AttributeUsageAttribute>());

        Assert.Equal(AttributeTargets.Class | AttributeTargets.Struct, usage.ValidOn);
        Assert.False(usage.Inherited);
        Assert.True(usage.AllowMultiple);
    }
}
