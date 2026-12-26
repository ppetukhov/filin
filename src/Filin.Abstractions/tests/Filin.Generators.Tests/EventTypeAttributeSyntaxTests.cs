namespace Filin.Generators.Tests;

public sealed class EventTypeAttributeSyntaxTests
{
    [Fact]
    public void TryGetUInt32_HandlesAllSupportedConstantTypes()
    {
        Assert.True(EventTypeAttributeSyntax.TryGetUInt32(42u, out var uintResult));
        Assert.Equal(42u, uintResult);
        Assert.True(EventTypeAttributeSyntax.TryGetUInt32(uint.MaxValue, out var maxResult));
        Assert.Equal(uint.MaxValue, maxResult);

        Assert.True(EventTypeAttributeSyntax.TryGetUInt32(7, out var intResult));
        Assert.Equal(7u, intResult);
        Assert.True(EventTypeAttributeSyntax.TryGetUInt32((ushort)9, out var ushortResult));
        Assert.Equal(9u, ushortResult);
        Assert.True(EventTypeAttributeSyntax.TryGetUInt32((byte)3, out var byteResult));
        Assert.Equal(3u, byteResult);
        Assert.True(EventTypeAttributeSyntax.TryGetUInt32((short)11, out var shortResult));
        Assert.Equal(11u, shortResult);
        Assert.True(EventTypeAttributeSyntax.TryGetUInt32((sbyte)5, out var sbyteResult));
        Assert.Equal(5u, sbyteResult);
    }

    [Fact]
    public void TryGetUInt32_RejectsUnsupportedOrNegativeValues()
    {
        Assert.False(EventTypeAttributeSyntax.TryGetUInt32(-1, out var negativeIntResult));
        Assert.Equal(0u, negativeIntResult);
        Assert.False(EventTypeAttributeSyntax.TryGetUInt32((short)-1, out _));
        Assert.False(EventTypeAttributeSyntax.TryGetUInt32((sbyte)-1, out _));
        Assert.False(EventTypeAttributeSyntax.TryGetUInt32(5L, out _));
        Assert.False(EventTypeAttributeSyntax.TryGetUInt32("5", out _));
        Assert.False(EventTypeAttributeSyntax.TryGetUInt32(null, out var nullResult));
        Assert.Equal(0u, nullResult);
    }

    [Fact]
    public void HasVersionParameter_DetectsUInt32ConstructorParameter()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("WithoutVersion")]
            public sealed class WithoutVersion;

            [EventType("WithVersion", 1)]
            public sealed class WithVersion;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var withoutVersion = CodeFixTestHelper.GetAttributeConstructor(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 0));
        var withVersion = CodeFixTestHelper.GetAttributeConstructor(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 1));

        Assert.False(EventTypeAttributeSyntax.HasVersionParameter(withoutVersion));
        Assert.True(EventTypeAttributeSyntax.HasVersionParameter(withVersion));
    }

    [Fact]
    public void TryGetDeclaration_ResolvesPositionalNamedAndOutOfOrderArguments()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("Created")]
            public sealed class Created;

            [EventType("Renamed", 2)]
            public sealed class Renamed;

            [EventType(version: 3, eventType: "OutOfOrder")]
            public sealed class OutOfOrder;

            [EventType(eventType: "Named", version: 4)]
            public sealed class Named;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var eventTypeAttribute = model.Compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.True(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 0),
            eventTypeAttribute,
            cancellationToken,
            out var created));
        Assert.Equal("Created", created.Name);
        Assert.Equal(0u, created.Version);
        Assert.False(created.VersionSpecified);
        Assert.Equal("Created", created.CanonicalName);

        Assert.True(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 1),
            eventTypeAttribute,
            cancellationToken,
            out var renamed));
        Assert.Equal("Renamed", renamed.Name);
        Assert.Equal(2u, renamed.Version);
        Assert.True(renamed.VersionSpecified);
        Assert.Equal("Renamed@2", renamed.CanonicalName);

        Assert.True(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 2),
            eventTypeAttribute,
            cancellationToken,
            out var outOfOrder));
        Assert.Equal("OutOfOrder", outOfOrder.Name);
        Assert.Equal(3u, outOfOrder.Version);
        Assert.True(outOfOrder.VersionSpecified);

        Assert.True(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 3),
            eventTypeAttribute,
            cancellationToken,
            out var named));
        Assert.Equal("Named", named.Name);
        Assert.Equal(4u, named.Version);
        Assert.True(named.VersionSpecified);
    }

    [Fact]
    public void TryGetDeclaration_WithoutArgumentList_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType]
            public sealed class MissingArguments;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var eventTypeAttribute = model.Compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");

        Assert.False(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType"),
            eventTypeAttribute,
            TestContext.Current.CancellationToken,
            out _));
    }

    [Fact]
    public void TryGetDeclaration_ForeignAttribute_ReturnsFalse()
    {
        const string source = """
            using System;

            namespace Other
            {
                [AttributeUsage(AttributeTargets.Class)]
                public sealed class EventTypeAttribute(string eventType, uint version) : Attribute;
            }

            namespace Sample
            {
                [Other.EventType("Foreign", 1)]
                public sealed class ForeignEvent;
            }
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var eventTypeAttribute = model.Compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");

        Assert.False(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType"),
            eventTypeAttribute,
            TestContext.Current.CancellationToken,
            out _));
    }

    [Fact]
    public void TryGetDeclaration_NonConstantOrInvalidNameAndVersion_ReturnsFalse()
    {
        const string source = """
            using Filin;

            namespace Sample;

            public static class Values
            {
                public static readonly string Name = "DynamicName";
                public static readonly uint Version = 1;
            }

            [EventType(Values.Name)]
            public sealed class NonConstantName;

            [EventType("NonConstantVersion", Values.Version)]
            public sealed class NonConstantVersion;

            [EventType(null)]
            public sealed class NullName;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var eventTypeAttribute = model.Compilation.GetTypeByMetadataName("Filin.EventTypeAttribute")
            ?? throw new InvalidOperationException("EventTypeAttribute was not found.");
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.False(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 0),
            eventTypeAttribute,
            cancellationToken,
            out _));
        Assert.False(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 1),
            eventTypeAttribute,
            cancellationToken,
            out _));
        Assert.False(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventType", 2),
            eventTypeAttribute,
            cancellationToken,
            out _));
    }

    [Fact]
    public void TryGetDeclaration_MissingRawName_ReturnsFalse()
    {
        const string source = """
            using System;

            namespace Sample;

            [AttributeUsage(AttributeTargets.Class)]
            public sealed class VersionOnlyAttribute(uint version) : Attribute;

            [VersionOnly(5)]
            public sealed class VersionOnlyEvent;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var versionOnlyAttribute = model.Compilation.GetTypeByMetadataName("Sample.VersionOnlyAttribute")
            ?? throw new InvalidOperationException("VersionOnlyAttribute was not found.");
        var attribute = CodeFixTestHelper.FindAttribute(tree, "VersionOnly");

        Assert.False(EventTypeAttributeSyntax.TryGetDeclaration(
            model,
            attribute,
            versionOnlyAttribute,
            TestContext.Current.CancellationToken,
            out _));
    }
}
