using System.Reflection;

using Filin.Generators.Extensions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators.Tests;

public sealed class CoverageSupplementTests
{
    [Fact]
    public void EventTag_IWithQueryTagsPartialClass_GeneratesInstanceTagsOnly()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventTag("shared")]
            public sealed partial class TaggedQuery : IWithQueryTags;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        var generated = Assert.Single(result.Sources);
        Assert.Equal("Tags.g.cs", generated.HintName);
        Assert.Contains("\"shared\"", generated.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(result.Sources, static item => item.HintName == "TagExtensions.g.cs");
    }

    [Fact]
    public void EventTagComparer_ComparesTagsMembersAndTargets()
    {
        const string source = """
            namespace Sample;

            public sealed class TargetA
            {
                public int Value { get; set; }

                public int Other { get; set; }
            }

            public sealed class TargetB
            {
                public int Value { get; set; }

                public int Other { get; set; }
            }
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var tree = compilation.SyntaxTrees.Last();
        var model = compilation.GetSemanticModel(tree);
        var declarations = tree.GetRoot(TestContext.Current.CancellationToken)
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .ToArray();
        var targetA = GetDeclaredType(model, declarations[0]);
        var targetB = GetDeclaredType(model, declarations[1]);
        var propertyAValue = GetProperty(targetA, "Value");
        var propertyAOther = GetProperty(targetA, "Other");
        var propertyBValue = GetProperty(targetB, "Value");
        var propertyBOther = GetProperty(targetB, "Other");

        var generatorAssembly = typeof(EventTypeCatalog).Assembly;
        var codeGeneratorType = generatorAssembly.GetType("Filin.Generators.CodeGenerator", throwOnError: true)!;
        var eventTagType = GetNestedType(codeGeneratorType, "EventTag");
        var eventTagMemberType = GetNestedType(codeGeneratorType, "EventTagMember");
        var parserType = GetNestedType(codeGeneratorType, "EventTagsParser");
        var comparerType = GetNestedType(parserType, "EventTagComparer");
        var objectSpecType = generatorAssembly.GetType("Filin.Generators.Specs.ObjectSpec", throwOnError: true)!;
        var propertySpecType = generatorAssembly.GetType("Filin.Generators.Specs.PropertySpec", throwOnError: true)!;
        var comparer = comparerType.GetField(
            "Instance",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null)
            ?? throw new InvalidOperationException("EventTagComparer.Instance was not found.");
        var compareMethod = comparerType.GetMethod(
            "Compare",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            new[] { eventTagType, eventTagType },
            null)
            ?? throw new InvalidOperationException("EventTagComparer.Compare was not found.");
        var equalsMethod = comparerType.GetMethod(
            "Equals",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            new[] { eventTagType, eventTagType },
            null)
            ?? throw new InvalidOperationException("EventTagComparer.Equals was not found.");

        var specA = CreateReflectionInstance(objectSpecType, targetA);
        var specB = CreateReflectionInstance(objectSpecType, targetB);
        var propertySpecAValue = CreateReflectionInstance(propertySpecType, propertyAValue);
        var propertySpecAOther = CreateReflectionInstance(propertySpecType, propertyAOther);
        var propertySpecBValue = CreateReflectionInstance(propertySpecType, propertyBValue);
        var propertySpecBOther = CreateReflectionInstance(propertySpecType, propertyBOther);
        var tagA = CreateReflectionInstance(eventTagType, "tag", specA, "tag");
        var tagB = CreateReflectionInstance(eventTagType, "tag", specB, "tag");
        var memberA = CreateReflectionInstance(eventTagMemberType, "tag", specA, "tag", propertySpecAValue);
        var memberASame = CreateReflectionInstance(eventTagMemberType, "tag", specA, "tag", propertySpecAValue);
        var memberAOther = CreateReflectionInstance(eventTagMemberType, "tag", specA, "tag", propertySpecAOther);
        var memberB = CreateReflectionInstance(eventTagMemberType, "tag", specB, "tag", propertySpecBValue);
        var memberBOther = CreateReflectionInstance(eventTagMemberType, "tag", specB, "tag", propertySpecBOther);

        int CompareTags(object left, object right) => (int)compareMethod.Invoke(comparer, new[] { left, right })!;
        bool TagsEqual(object left, object right) => (bool)equalsMethod.Invoke(comparer, new[] { left, right })!;

        Assert.Equal(0, CompareTags(tagA, tagA));
        Assert.NotEqual(0, CompareTags(tagA, tagB));
        Assert.Equal(-1, CompareTags(memberA, tagB));
        Assert.Equal(1, CompareTags(tagB, memberA));
        Assert.Equal(0, CompareTags(memberA, memberASame));
        Assert.Equal(0, CompareTags(memberA, memberB));
        Assert.NotEqual(0, CompareTags(memberA, memberBOther));
        Assert.Equal(0, CompareTags(memberA, memberAOther));
        Assert.True(TagsEqual(memberA, memberASame));
        Assert.False(TagsEqual(memberA, memberAOther));
        Assert.False(TagsEqual(memberA, memberB));
        Assert.False(TagsEqual(memberA, tagA));
        Assert.False(TagsEqual(tagA, memberA));
        Assert.True(TagsEqual(tagA, tagA));
    }

    [Fact]
    public void EventType_OnRecordStructAndNullName_IsIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [EventType("RecordStructEvent")]
            public readonly record struct RecordStructEvent;

            [EventType(null)]
            public sealed class NullNamedEvent;
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void Query_OnRecordStruct_IsIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "Known")]
            [QueryTags(1, "tag")]
            [QueryTagParameters(1, "tag")]
            public readonly record struct RecordStructQuery;
            """;

        var result = GeneratorHarness.Run(source);

        Assert.Empty(result.Sources);
    }

    [Fact]
    public void Query_NullAndWhitespaceValues_AreTrimmedAndIgnored()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [ProjectorId("projector-null-values")]
            [QueryEventTypes(1, null, "  ", "Known")]
            [QueryTags(1, null, "  ", "tag")]
            [QueryTagParameters(1, null, "  ", "param")]
            public sealed partial class ProjectorWithNullValues : IProjector<ProjectorWithNullValuesState>
            {
                public static ProjectorWithNullValuesState Project(DcbEventSequenced domainEvent, ProjectorWithNullValuesState state) => throw new NotImplementedException();
                public static ProjectorWithNullValuesState Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            }

            public sealed record ProjectorWithNullValuesState;
            """;

        var result = GeneratorTestHelper.RunAndAssertCompiles(source);

        Assert.Contains(result.Sources, static generated =>
            generated.HintName == "Queries.g.cs" &&
            generated.Text.Contains("Known", StringComparison.Ordinal) &&
            generated.Text.Contains("tag", StringComparison.Ordinal) &&
            generated.Text.Contains("param", StringComparison.Ordinal));
    }

    [Fact]
    public void QueryEventTypeSelection_SkipsNonStringValues()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes(1, null, "Valid")]
            public sealed class Projector;
            """;

        var (_, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var targetType = GetType(model.Compilation, "Sample.Projector");
        var queryEventTypesAttribute = GetType(model.Compilation, "Filin.QueryEventTypesAttribute");

        var selection = QueryEventTypeSelection.Get(targetType, queryEventTypesAttribute, queryId: 1);

        Assert.True(selection.HasDeclaration);
        Assert.False(selection.HasInvalidNames);
        Assert.Equal(["Valid"], selection.Names.ToArray());
    }

    [Fact]
    public void StringExtensions_HandleKeywordsAndIdentifiers()
    {
        Assert.Equal("@class", "class".EscapeIdentifier());
        Assert.Equal("Plain", "Plain".EscapeIdentifier());
        Assert.Equal("class", "class".ToIdentifier().ValueText);
        Assert.Equal("class", "@class".ToIdentifier().ValueText);
        Assert.Equal("Plain", "Plain".ToIdentifierName().Identifier.ValueText);
        Assert.Equal("abc", "abc".GetLiteralExpression().Token.ValueText);
    }

    static INamedTypeSymbol GetDeclaredType(SemanticModel model, ClassDeclarationSyntax declaration)
    {
        if (model.GetDeclaredSymbol(declaration, TestContext.Current.CancellationToken) is not INamedTypeSymbol type)
        {
            throw new InvalidOperationException("Type symbol was not resolved.");
        }

        return type;
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");

    static IPropertySymbol GetProperty(INamedTypeSymbol type, string name) =>
        type.GetMembers(name).OfType<IPropertySymbol>().Single();

    static Type GetNestedType(Type type, string name) =>
        type.GetNestedType(name, BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException($"Nested type '{name}' was not found.");

    static object CreateReflectionInstance(Type type, params object?[] arguments)
    {
        foreach (var constructor in type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            var parameters = constructor.GetParameters();

            if (parameters.Length != arguments.Length)
            {
                continue;
            }

            var matches = true;

            for (var index = 0; index < parameters.Length; index++)
            {
                if (arguments[index] is { } value && !parameters[index].ParameterType.IsInstanceOfType(value))
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return constructor.Invoke(arguments);
            }
        }

        throw new InvalidOperationException($"Matching constructor for '{type.FullName}' was not found.");
    }
}
