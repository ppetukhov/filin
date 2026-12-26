using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class QuerySyntaxHelperTests
{
    [Fact]
    public void QueryEventTypesSyntax_GetParameter_HandlesNamedPositionalMissingAndEmptyConstructors()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            [QueryEventTypes(1, "A")]
            public sealed class Valid;

            [QueryEventTypes(unknown: "A")]
            public sealed class UnknownNamed;

            [QueryEventTypes(eventTypes: "A")]
            public sealed class OnlyEventTypes;

            [AttributeUsage(AttributeTargets.All)]
            public sealed class EmptyAttribute : Attribute;

            [Obsolete]
            public sealed class NoArguments;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var validAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes", 0);
        var validConstructor = CodeFixTestHelper.GetAttributeConstructor(model, validAttribute);
        var validArguments = validAttribute.ArgumentList!.Arguments;

        var queryIdParameter = QueryEventTypesSyntax.GetParameter(validConstructor, 0, validArguments[0]);
        Assert.NotNull(queryIdParameter);
        Assert.Equal("queryId", queryIdParameter.Name);

        var eventTypesParameter = QueryEventTypesSyntax.GetParameter(validConstructor, 1, validArguments[1]);
        Assert.NotNull(eventTypesParameter);
        Assert.Equal("eventTypes", eventTypesParameter.Name);
        Assert.Same(eventTypesParameter, QueryEventTypesSyntax.GetParameter(validConstructor, 5, validArguments[1]));

        var onlyEventTypesAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes", 2);
        var onlyEventTypesConstructor = CodeFixTestHelper.GetAttributeConstructor(model, onlyEventTypesAttribute);
        var namedParameter = QueryEventTypesSyntax.GetParameter(
            onlyEventTypesConstructor,
            0,
            onlyEventTypesAttribute.ArgumentList!.Arguments[0]);
        Assert.NotNull(namedParameter);
        Assert.Equal("eventTypes", namedParameter.Name);

        var unknownAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryEventTypes", 1);
        Assert.Null(QueryEventTypesSyntax.GetParameter(
            validConstructor,
            0,
            unknownAttribute.ArgumentList!.Arguments[0]));

        var emptyConstructor = (model.Compilation.GetTypeByMetadataName("Sample.EmptyAttribute")
            ?? throw new InvalidOperationException("EmptyAttribute was not found."))
            .InstanceConstructors
            .Single();
        Assert.Null(QueryEventTypesSyntax.GetParameter(emptyConstructor, 0, validArguments[0]));

        Assert.True(QueryEventTypesSyntax.HasEventTypeArguments(validAttribute, validConstructor));
        Assert.False(QueryEventTypesSyntax.HasEventTypeArguments(
            CodeFixTestHelper.FindAttribute(tree, "Obsolete"),
            validConstructor));
    }

    [Fact]
    public void QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds()
    {
        const string source = """
            using System;

            using Filin;

            namespace Sample;

            [Obsolete]
            public sealed class NoArguments;

            [QueryTags("course")]
            public sealed class ValidTags;

            [QueryTags(1, "course")]
            public sealed class ValidTagsWithId;

            [QueryTags(queryId: 2, eventTags: "course")]
            public sealed class NamedQueryTags;

            [QueryTags(eventTags: "course", queryId: 3)]
            public sealed class OutOfOrderQueryTags;

            public static class QueryIds
            {
                public static readonly int Value = 1;
            }

            [QueryTags(QueryIds.Value, "course")]
            public sealed class NonConstantQueryId;
            """;

        var (tree, model) = CodeFixTestHelper.CreateSyntaxModel(source);
        var cancellationToken = TestContext.Current.CancellationToken;
        var noArguments = CodeFixTestHelper.FindAttribute(tree, "Obsolete");
        var validWithId = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 1);
        var validWithIdConstructor = CodeFixTestHelper.GetAttributeConstructor(model, validWithId);

        Assert.True(QueryAttributeSyntax.TryGetQueryIdArgument(
            noArguments,
            validWithIdConstructor,
            model,
            cancellationToken,
            out var missingArgument,
            out var missingQueryId));
        Assert.Null(missingArgument);
        Assert.Equal(0, missingQueryId);
        Assert.Empty(QueryAttributeSyntax.GetValueExpressions(noArguments, validWithIdConstructor));
        Assert.False(QueryAttributeSyntax.HasValueArguments(noArguments, validWithIdConstructor));

        Assert.True(QueryAttributeSyntax.TryGetQueryIdArgument(
            validWithId,
            validWithIdConstructor,
            model,
            cancellationToken,
            out var idArgument,
            out var queryId));
        Assert.NotNull(idArgument);
        Assert.Equal(1, queryId);
        Assert.True(QueryAttributeSyntax.TryGetQueryId(validWithId, validWithIdConstructor, model, cancellationToken, out var queryIdOnly));
        Assert.Equal(1, queryIdOnly);

        var namedAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 2);
        Assert.True(QueryAttributeSyntax.TryGetQueryId(
            namedAttribute,
            CodeFixTestHelper.GetAttributeConstructor(model, namedAttribute),
            model,
            cancellationToken,
            out var namedQueryId));
        Assert.Equal(2, namedQueryId);

        var outOfOrderAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 3);
        Assert.True(QueryAttributeSyntax.TryGetQueryId(
            outOfOrderAttribute,
            CodeFixTestHelper.GetAttributeConstructor(model, outOfOrderAttribute),
            model,
            cancellationToken,
            out var outOfOrderQueryId));
        Assert.Equal(3, outOfOrderQueryId);

        var nonConstantAttribute = CodeFixTestHelper.FindAttribute(tree, "QueryTags", 4);
        Assert.False(QueryAttributeSyntax.TryGetQueryIdArgument(
            nonConstantAttribute,
            CodeFixTestHelper.GetAttributeConstructor(model, nonConstantAttribute),
            model,
            cancellationToken,
            out _, out _));
    }

    [Fact]
    public void QueryEventTypeSelection_ResolvesNamesInvalidFlagsAndQueryIds()
    {
        const string source = """
            using Filin;

            namespace Sample;

            [QueryEventTypes("CourseCreated", "Bad\tName")]
            public sealed class DefaultQuery;

            [QueryEventTypes(1, "CourseCreated")]
            [QueryEventTypes(2, "CourseRenamed")]
            public sealed class NumberedQuery;

            [QueryEventTypes("OnlyEventTypes")]
            public sealed class ParamsQuery;

            [QueryEventTypes(3)]
            public sealed class EmptyQuery;
            """;

        var compilation = GeneratorHarness.CreateCompilation(source);
        var queryEventTypesAttribute = compilation.GetTypeByMetadataName("Filin.QueryEventTypesAttribute")
            ?? throw new InvalidOperationException("QueryEventTypesAttribute was not found.");
        var defaultQuery = GetType(compilation, "Sample.DefaultQuery");
        var numberedQuery = GetType(compilation, "Sample.NumberedQuery");
        var paramsQuery = GetType(compilation, "Sample.ParamsQuery");
        var emptyQuery = GetType(compilation, "Sample.EmptyQuery");

        var defaultSelection = QueryEventTypeSelection.Get(defaultQuery, queryEventTypesAttribute, 0);
        Assert.Equal(["CourseCreated"], defaultSelection.Names);
        Assert.True(defaultSelection.HasInvalidNames);
        Assert.True(defaultSelection.HasDeclaration);
        Assert.False(defaultSelection.AllowsAnyEventType);

        var numberedSelection = QueryEventTypeSelection.Get(numberedQuery, queryEventTypesAttribute, 1);
        Assert.Equal(["CourseCreated"], numberedSelection.Names);
        Assert.False(numberedSelection.HasInvalidNames);
        Assert.True(numberedSelection.HasDeclaration);
        Assert.False(numberedSelection.AllowsAnyEventType);

        var missingSelection = QueryEventTypeSelection.Get(numberedQuery, queryEventTypesAttribute, 0);
        Assert.Empty(missingSelection.Names);
        Assert.False(missingSelection.HasDeclaration);

        var emptySelection = QueryEventTypeSelection.Get(emptyQuery, queryEventTypesAttribute, 3);
        Assert.Empty(emptySelection.Names);
        Assert.True(emptySelection.HasDeclaration);
        Assert.True(emptySelection.AllowsAnyEventType);

        Assert.Equal([0], QueryEventTypeSelection.GetQueryIds(paramsQuery, queryEventTypesAttribute));
        Assert.Equal([0], QueryEventTypeSelection.GetQueryIds(defaultQuery, queryEventTypesAttribute));
        Assert.Equal([1, 2], QueryEventTypeSelection.GetQueryIds(numberedQuery, queryEventTypesAttribute));
        Assert.Equal([3], QueryEventTypeSelection.GetQueryIds(emptyQuery, queryEventTypesAttribute));
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");
}
