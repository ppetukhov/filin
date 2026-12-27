using System.Reflection;

using Filin;

namespace Filin.Abstractions.Tests;

public sealed class ChainedProjectorAttributeTests
{
    [Fact]
    public void Constructor_WithNameAndVersion_SetsProperties()
    {
        var attribute = new ChainedProjectorAttribute("RenewLoanStateProjector", 2);

        Assert.Equal("RenewLoanStateProjector", attribute.Name);
        Assert.Equal(2u, attribute.Version);
    }

    [Fact]
    public void Constructor_WithNameOnly_DefaultsVersionToZero()
    {
        var attribute = new ChainedProjectorAttribute("RenewLoanStateProjector");

        Assert.Equal("RenewLoanStateProjector", attribute.Name);
        Assert.Equal(0u, attribute.Version);
    }

    [Fact]
    public void AttributeUsage_AllowsClassesAndStructsOnly()
    {
        var usage = Assert.IsType<AttributeUsageAttribute>(
            typeof(ChainedProjectorAttribute).GetCustomAttribute<AttributeUsageAttribute>());

        Assert.Equal(AttributeTargets.Class | AttributeTargets.Struct, usage.ValidOn);
        Assert.False(usage.Inherited);
        Assert.False(usage.AllowMultiple);
    }
}
