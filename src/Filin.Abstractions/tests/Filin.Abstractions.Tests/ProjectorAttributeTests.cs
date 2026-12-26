using System.Reflection;

using Filin;

namespace Filin.Abstractions.Tests;

public sealed class ProjectorAttributeTests
{
    [Fact]
    public void Constructor_WithNameAndVersion_SetsProperties()
    {
        var attribute = new ProjectorAttribute("CreateCourse", 2);

        Assert.Equal("CreateCourse", attribute.Name);
        Assert.Equal(2u, attribute.Version);
        Assert.False(attribute.InMemoryOnly);
    }

    [Fact]
    public void InMemoryOnly_CanBeSet()
    {
        var attribute = new ProjectorAttribute("CreateCourse") { InMemoryOnly = true };

        Assert.True(attribute.InMemoryOnly);
    }

    [Fact]
    public void Constructor_WithNameOnly_DefaultsVersionToZero()
    {
        var attribute = new ProjectorAttribute("CreateCourse");

        Assert.Equal("CreateCourse", attribute.Name);
        Assert.Equal(0u, attribute.Version);
    }

    [Fact]
    public void AttributeUsage_AllowsClassesAndStructsOnly()
    {
        var usage = Assert.IsType<AttributeUsageAttribute>(
            typeof(ProjectorAttribute).GetCustomAttribute<AttributeUsageAttribute>());

        Assert.Equal(AttributeTargets.Class | AttributeTargets.Struct, usage.ValidOn);
        Assert.False(usage.Inherited);
        Assert.False(usage.AllowMultiple);
    }
}
