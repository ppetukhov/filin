using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Filin.Generators.Tests;

public sealed class CommandQueryEventTagAnalysisTests
{
    [Fact]
    public void HasGeneratedCodeAttribute_HandlesNullAndMissingAttribute()
    {
        const string source = """
            using System.CodeDom.Compiler;

            namespace Sample;

            public sealed class Holder
            {
                [GeneratedCode("Filin.Generators", "1.0")]
                public void WithAttribute()
                {
                }

                public void WithoutAttribute()
                {
                }
            }
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var holder = compilation.GetTypeByMetadataName("Sample.Holder")
            ?? throw new InvalidOperationException("Holder was not found.");
        var withAttribute = holder.GetMembers("WithAttribute").OfType<IMethodSymbol>().Single();
        var withoutAttribute = holder.GetMembers("WithoutAttribute").OfType<IMethodSymbol>().Single();
        var generatedCodeAttribute = compilation.GetTypeByMetadataName("System.CodeDom.Compiler.GeneratedCodeAttribute");

        Assert.False(CommandQueryEventTagAnalysis.HasGeneratedCodeAttribute(withAttribute, generatedCodeAttribute: null));
        Assert.True(CommandQueryEventTagAnalysis.HasGeneratedCodeAttribute(withAttribute, generatedCodeAttribute));
        Assert.False(CommandQueryEventTagAnalysis.HasGeneratedCodeAttribute(withoutAttribute, generatedCodeAttribute));
    }

    [Theory]
    [InlineData("course", true, "course", true)]
    [InlineData("course:42", true, "course", true)]
    [InlineData("course:sub:extra", true, "course:sub", true)]
    [InlineData("course", true, "course:sub", false)]
    [InlineData("course:42", false, "course", true)]
    [InlineData("course", false, "course", false)]
    [InlineData("course:sub", false, "course:sub", false)]
    [InlineData("other:1", false, "course", false)]
    [InlineData("Course:1", false, "course", false)]
    public void IsTagUsed_MatchesDynamicAndFixedTags(string tag, bool isDynamic, string sourceTag, bool expected)
    {
        Assert.Equal(expected, CommandQueryEventTagAnalysis.IsTagUsed(tag, isDynamic, sourceTag));
    }

    [Fact]
    public void GetMetadataFullName_HandlesGlobalNamespacedAndNestedTypes()
    {
        const string source = """
            public sealed class GlobalType
            {
                public sealed class Nested;
            }

            namespace Sample.Deep
            {
                public sealed class Outer
                {
                    public sealed class Inner;
                }
            }
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var globalType = compilation.GetTypeByMetadataName("GlobalType")
            ?? throw new InvalidOperationException("GlobalType was not found.");
        var globalNested = globalType.GetTypeMembers("Nested").Single();
        var namespacedType = compilation.GetTypeByMetadataName("Sample.Deep.Outer")
            ?? throw new InvalidOperationException("Outer was not found.");
        var namespacedNested = namespacedType.GetTypeMembers("Inner").Single();

        Assert.Equal("GlobalType", CommandQueryEventTagAnalysis.GetMetadataFullName(globalType));
        Assert.Equal("GlobalType+Nested", CommandQueryEventTagAnalysis.GetMetadataFullName(globalNested));
        Assert.Equal("Sample.Deep.Outer", CommandQueryEventTagAnalysis.GetMetadataFullName(namespacedType));
        Assert.Equal("Sample.Deep.Outer+Inner", CommandQueryEventTagAnalysis.GetMetadataFullName(namespacedNested));
    }

    [Fact]
    public void GetStateTypesAndProjectorStateTypes_DeduplicatesAndSkipsNonMatchingInterfaces()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            public sealed class StateA;
            public sealed class StateB;

            public abstract class MultiTarget : ICommand<StateA>, IQuery<StateA>, ICommand<StateB>;

            public abstract class GenericTarget<T> : ICommand<T>
                where T : notnull;

            public abstract class NonTarget : IComparable;

            public abstract class ProjectorA : IProjector<StateA>;

            public abstract class ProjectorBoth : IProjector<StateA>, IProjector<StateB>;

            public abstract class GenericProjector<T> : IProjector<T>
                where T : notnull;

            public abstract class NotProjector : IComparable;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var commandInterface = compilation.GetTypeByMetadataName("Filin.ICommand`1")
            ?? throw new InvalidOperationException("ICommand was not found.");
        var queryInterface = compilation.GetTypeByMetadataName("Filin.IQuery`1")
            ?? throw new InvalidOperationException("IQuery was not found.");
        var projectorInterface = compilation.GetTypeByMetadataName("Filin.IProjector`1")
            ?? throw new InvalidOperationException("IProjector was not found.");
        var stateA = compilation.GetTypeByMetadataName("Sample.StateA")
            ?? throw new InvalidOperationException("StateA was not found.");
        var stateB = compilation.GetTypeByMetadataName("Sample.StateB")
            ?? throw new InvalidOperationException("StateB was not found.");
        var multiTarget = compilation.GetTypeByMetadataName("Sample.MultiTarget")
            ?? throw new InvalidOperationException("MultiTarget was not found.");
        var genericTarget = compilation.GetTypeByMetadataName("Sample.GenericTarget`1")
            ?? throw new InvalidOperationException("GenericTarget was not found.");
        var nonTarget = compilation.GetTypeByMetadataName("Sample.NonTarget")
            ?? throw new InvalidOperationException("NonTarget was not found.");

        var stateTypes = CommandQueryEventTagAnalysis.GetStateTypes(multiTarget, commandInterface, queryInterface);

        Assert.Equal(2, stateTypes.Length);
        Assert.Contains(stateTypes, state => SymbolEqualityComparer.Default.Equals(state, stateA));
        Assert.Contains(stateTypes, state => SymbolEqualityComparer.Default.Equals(state, stateB));
        Assert.Empty(CommandQueryEventTagAnalysis.GetStateTypes(genericTarget, commandInterface, queryInterface));
        Assert.Empty(CommandQueryEventTagAnalysis.GetStateTypes(nonTarget, commandInterface, queryInterface));

        var projectorA = compilation.GetTypeByMetadataName("Sample.ProjectorA")
            ?? throw new InvalidOperationException("ProjectorA was not found.");
        var projectorBoth = compilation.GetTypeByMetadataName("Sample.ProjectorBoth")
            ?? throw new InvalidOperationException("ProjectorBoth was not found.");
        var genericProjector = compilation.GetTypeByMetadataName("Sample.GenericProjector`1")
            ?? throw new InvalidOperationException("GenericProjector was not found.");
        var notProjector = compilation.GetTypeByMetadataName("Sample.NotProjector")
            ?? throw new InvalidOperationException("NotProjector was not found.");

        var projectorStates = CommandQueryEventTagAnalysis.GetProjectorStateTypes(projectorA, projectorInterface);

        Assert.Single(projectorStates);
        Assert.True(SymbolEqualityComparer.Default.Equals(stateA, projectorStates[0]));

        var bothStates = CommandQueryEventTagAnalysis.GetProjectorStateTypes(projectorBoth, projectorInterface);

        Assert.Equal(2, bothStates.Length);
        Assert.Contains(bothStates, state => SymbolEqualityComparer.Default.Equals(state, stateA));
        Assert.Contains(bothStates, state => SymbolEqualityComparer.Default.Equals(state, stateB));
        Assert.Empty(CommandQueryEventTagAnalysis.GetProjectorStateTypes(genericProjector, projectorInterface));
        Assert.Empty(CommandQueryEventTagAnalysis.GetProjectorStateTypes(notProjector, projectorInterface));
    }

    [Fact]
    public void HasUserGetTagsMethod_IgnoresGeneratedMethodsAndBaseStaticPrivateAbstractMethods()
    {
        const string userSource = """
            using Filin;

            namespace Sample;

            public partial class GeneratedTagsHolder : IWithQueryTags;

            public partial class MixedTagsHolder : IWithQueryTags;

            public partial class MixedTagsHolder
            {
                public Tags GetTags() => default;
            }

            public sealed class ExplicitTagsHolder : IWithQueryTags
            {
                Tags IWithQueryTags.GetTags() => [];
            }

            public class BasePublicTags
            {
                public Tags GetTags() => default;
            }

            public sealed class InheritedPublicTags : BasePublicTags;

            public class BaseStaticTags
            {
                public static Tags GetTags() => default;
            }

            public sealed class InheritedStaticTags : BaseStaticTags;

            public class BasePrivateTags
            {
                private Tags GetTags() => default;
            }

            public sealed class InheritedPrivateTags : BasePrivateTags;

            public abstract class BaseAbstractTags
            {
                public abstract Tags GetTags();
            }

            public abstract class InheritedAbstractTags : BaseAbstractTags;

            public sealed class ParameterizedTags
            {
                public Tags GetTags(int value) => default;
            }

            public sealed class PlainType;
            """;
        const string generatedSource = """
            // <auto-generated/>
            using Filin;

            namespace Sample;

            public partial class GeneratedTagsHolder
            {
                public Tags GetTags() => default;
            }
            """;
        var compilation = GeneratorHarness.CreateCompilation(userSource)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText(
                generatedSource,
                new CSharpParseOptions(LanguageVersion.Preview),
                cancellationToken: TestContext.Current.CancellationToken));

        Assert.False(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.GeneratedTagsHolder")));
        Assert.True(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.MixedTagsHolder")));
        Assert.True(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.ExplicitTagsHolder")));
        Assert.True(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.InheritedPublicTags")));
        Assert.False(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.InheritedStaticTags")));
        Assert.False(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.InheritedPrivateTags")));
        Assert.False(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.InheritedAbstractTags")));
        Assert.False(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.ParameterizedTags")));
        Assert.False(CommandQueryEventTagAnalysis.HasUserGetTagsMethod(GetType(compilation, "Sample.PlainType")));
    }

    [Fact]
    public void TryGetEventTagInfo_ValidatesAttributeTargetAndValue()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class ForeignTagAttribute(string tag) : Attribute;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class ParameterlessAttribute : Attribute;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class IntTagAttribute(int tag) : Attribute;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class MethodAllowedTagAttribute(string tag) : Attribute;

            [EventTag("fixed")]
            public sealed class FixedEvent
            {
                [EventTag("dyn")]
                public Guid Id { get; init; }
            }

            public sealed record RecordEvent([EventTag("param")] Guid Id);

            [EventTag("   ")]
            public sealed class WhitespaceEvent;

            [ForeignTag("foreign")]
            public sealed class ForeignEvent;

            [Parameterless]
            public sealed class ParameterlessEvent;

            [IntTag(5)]
            public sealed class IntTagEvent;

            public sealed class MethodHolder
            {
                [MethodAllowedTagAttribute("method")]
                public void M()
                {
                }
            }
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTagAttribute = GetType(compilation, "Filin.EventTagAttribute");
        var parameterlessAttribute = GetType(compilation, "Sample.ParameterlessAttribute");
        var intTagAttribute = GetType(compilation, "Sample.IntTagAttribute");
        var methodAllowedTagAttribute = GetType(compilation, "Sample.MethodAllowedTagAttribute");

        var fixedAttribute = GetType(compilation, "Sample.FixedEvent").GetAttributes().Single();
        Assert.True(CommandQueryEventTagAnalysis.TryGetEventTagInfo(
            fixedAttribute,
            eventTagAttribute,
            out var fixedTag,
            out var fixedIsDynamic,
            out var fixedLocation));
        Assert.Equal("fixed", fixedTag);
        Assert.False(fixedIsDynamic);
        Assert.NotNull(fixedLocation);

        var propertyAttribute = GetType(compilation, "Sample.FixedEvent")
            .GetMembers("Id")
            .OfType<IPropertySymbol>()
            .Single()
            .GetAttributes()
            .Single();
        Assert.True(CommandQueryEventTagAnalysis.TryGetEventTagInfo(
            propertyAttribute,
            eventTagAttribute,
            out var propertyTag,
            out var propertyIsDynamic,
            out _));
        Assert.Equal("dyn", propertyTag);
        Assert.True(propertyIsDynamic);

        var parameterAttribute = GetType(compilation, "Sample.RecordEvent")
            .InstanceConstructors
            .SelectMany(static constructor => constructor.Parameters)
            .First(static parameter => string.Equals(parameter.Name, "Id", StringComparison.Ordinal))
            .GetAttributes()
            .Single();
        Assert.True(CommandQueryEventTagAnalysis.TryGetEventTagInfo(
            parameterAttribute,
            eventTagAttribute,
            out var parameterTag,
            out var parameterIsDynamic,
            out _));
        Assert.Equal("param", parameterTag);
        Assert.True(parameterIsDynamic);

        var whitespaceAttribute = GetType(compilation, "Sample.WhitespaceEvent").GetAttributes().Single();
        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(whitespaceAttribute, eventTagAttribute, out _, out _, out _));

        var foreignAttribute = GetType(compilation, "Sample.ForeignEvent").GetAttributes().Single();
        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(foreignAttribute, eventTagAttribute, out _, out _, out _));

        var parameterlessAttributeData = GetType(compilation, "Sample.ParameterlessEvent").GetAttributes().Single();
        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(parameterlessAttributeData, parameterlessAttribute, out _, out _, out _));

        var intAttribute = GetType(compilation, "Sample.IntTagEvent").GetAttributes().Single();
        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(intAttribute, intTagAttribute, out _, out _, out _));

        var methodAttribute = GetType(compilation, "Sample.MethodHolder")
            .GetMembers("M")
            .OfType<IMethodSymbol>()
            .Single()
            .GetAttributes()
            .Single();
        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(methodAttribute, methodAllowedTagAttribute, out _, out _, out _));
    }

    [Fact]
    public void TryGetEventTagTarget_ResolvesTypePropertyParameterAndRejectsUnsupportedSyntax()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            [EventTag("type")]
            public sealed class TaggedEvent
            {
                [EventTag("property")]
                public Guid Id { get; init; }
            }

            public sealed record TaggedRecord([EventTag("parameter")] Guid Id);

            public sealed class MethodHolder
            {
                [Obsolete("x")]
                public void M()
                {
                }
            }
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.True(CommandQueryEventTagAnalysis.TryGetEventTagTarget(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventTag", 0),
            cancellationToken,
            out var typeTarget,
            out var typeIsDynamic));
        Assert.Equal("TaggedEvent", typeTarget?.Name);
        Assert.False(typeIsDynamic);

        Assert.True(CommandQueryEventTagAnalysis.TryGetEventTagTarget(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventTag", 1),
            cancellationToken,
            out var propertyTarget,
            out var propertyIsDynamic));
        Assert.Equal("TaggedEvent", propertyTarget?.Name);
        Assert.True(propertyIsDynamic);

        Assert.True(CommandQueryEventTagAnalysis.TryGetEventTagTarget(
            model,
            CodeFixTestHelper.FindAttribute(tree, "EventTag", 2),
            cancellationToken,
            out var parameterTarget,
            out var parameterIsDynamic));
        Assert.Equal("TaggedRecord", parameterTarget?.Name);
        Assert.True(parameterIsDynamic);

        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagTarget(
            model,
            CodeFixTestHelper.FindAttribute(tree, "Obsolete"),
            cancellationToken,
            out var unsupportedTarget,
            out var unsupportedIsDynamic));
        Assert.Null(unsupportedTarget);
        Assert.False(unsupportedIsDynamic);

        var detachedAttribute = SyntaxFactory.Attribute(SyntaxFactory.ParseName("EventTag"));

        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagTarget(
            model,
            detachedAttribute,
            cancellationToken,
            out var detachedTarget,
            out var detachedIsDynamic));
        Assert.Null(detachedTarget);
        Assert.False(detachedIsDynamic);
    }

    [Fact]
    public void TryGetEventTagInfo_RejectsEventTagOnMethodParameter()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            public sealed class Holder
            {
                public void Handle([EventTag("parameter")] Guid id)
                {
                }
            }
            """;
        var compilation = GeneratorHarness.CreateCompilation(source);
        var eventTagAttribute = GetType(compilation, "Filin.EventTagAttribute");
        var method = GetType(compilation, "Sample.Holder").GetMembers("Handle").OfType<IMethodSymbol>().Single();
        var parameterAttribute = method.Parameters[0].GetAttributes().Single();

        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(
            parameterAttribute,
            eventTagAttribute,
            out _,
            out _,
            out _));
    }

    [Fact]
    public void TryGetEventTagInfo_RejectsMetadataAttributeWithoutSyntaxReference()
    {
        const string externalSource = """
            using Filin;

            namespace External;

            [EventTag("metadata")]
            public sealed class MetadataEvent;
            """;
        const string consumerSource = """
            namespace Consumer;

            public sealed class Placeholder;
            """;
        var externalCompilation = GeneratorHarness.CreateCompilation(externalSource, assemblyName: "ExternalEventTag");
        using var stream = new MemoryStream();
        var emitResult = externalCompilation.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(emitResult.Success, string.Join(Environment.NewLine, emitResult.Diagnostics));

        var reference = MetadataReference.CreateFromImage(stream.ToArray());
        var consumerCompilation = CSharpCompilation.Create(
            "Consumer",
            [CSharpSyntaxTree.ParseText(consumerSource, new CSharpParseOptions(LanguageVersion.Preview), cancellationToken: TestContext.Current.CancellationToken)],
            [.. GeneratorHarness.MetadataReferences, reference],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var metadataAttribute = GetType(consumerCompilation, "External.MetadataEvent").GetAttributes().Single();
        var eventTagAttribute = GetType(consumerCompilation, "Filin.EventTagAttribute");

        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagInfo(
            metadataAttribute,
            eventTagAttribute,
            out _,
            out _,
            out _));
    }

    [Fact]
    public void TryGetEventTagTarget_DetachedParameterAttribute_ReturnsFalse()
    {
        var (_, model) = CodeFixTestHelper.CreateSyntaxModel("public sealed class Sample;");
        var attribute = SyntaxFactory.Attribute(
            SyntaxFactory.ParseName("EventTag"),
            SyntaxFactory.AttributeArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.AttributeArgument(
                        SyntaxFactory.LiteralExpression(
                            SyntaxKind.StringLiteralExpression,
                            SyntaxFactory.Literal("value"))))));
        var parameter = SyntaxFactory
            .Parameter(SyntaxFactory.Identifier("value"))
            .WithAttributeLists(
                SyntaxFactory.SingletonList(
                    SyntaxFactory.AttributeList(
                        SyntaxFactory.SingletonSeparatedList(attribute))));
        var detachedAttribute = parameter.AttributeLists[0].Attributes[0];

        Assert.False(CommandQueryEventTagAnalysis.TryGetEventTagTarget(
            model,
            detachedAttribute,
            TestContext.Current.CancellationToken,
            out var target,
            out var isDynamic));
        Assert.Null(target);
        Assert.False(isDynamic);
    }

    [Fact]
    public void GetAttributeValueLocation_UsesAttributeLocation_WhenValueExpressionIsMissing()
    {
        const string source = """
            using System;

            namespace Sample;

            [Obsolete]
            public sealed class Marked;
            """;
        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);
        var attribute = CodeFixTestHelper.FindAttribute(tree, "Obsolete");
        var method = typeof(CommandQueryEventTagAnalysis).GetMethod(
            "GetAttributeValueLocation",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
            ?? throw new InvalidOperationException("Method 'GetAttributeValueLocation' was not found.");

        var location = (Location)method.Invoke(null, [attribute])!;

        Assert.Equal(attribute.GetLocation().SourceSpan, location.SourceSpan);
    }

    [Fact]
    public void GetAttributeValueExpression_ReturnsNullForMissingOrNamedOnlyArguments()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class NamedOnlyAttribute : Attribute
            {
                public string? Value { get; set; }
            }

            [Obsolete]
            public sealed class NoArguments;

            [NamedOnly(Value = "x")]
            public sealed class NamedOnlyArguments;

            [EventTag("value")]
            public sealed class WithValue;
            """;

        var (tree, _) = CodeFixTestHelper.CreateSyntaxModel(source);

        Assert.Null(CommandQueryEventTagAnalysis.GetAttributeValueExpression(CodeFixTestHelper.FindAttribute(tree, "Obsolete")));
        Assert.Null(CommandQueryEventTagAnalysis.GetAttributeValueExpression(CodeFixTestHelper.FindAttribute(tree, "NamedOnly")));

        var expression = CommandQueryEventTagAnalysis.GetAttributeValueExpression(CodeFixTestHelper.FindAttribute(tree, "EventTag"));

        Assert.NotNull(expression);
        Assert.Equal("\"value\"", expression.ToString());
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");
}
