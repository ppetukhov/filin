using Microsoft.CodeAnalysis;

namespace Filin.Generators.Tests;

public sealed class ProjectorTagIndexTests
{
    [Fact]
    public void CollectedSourceTags_HandleAttributesFromEmptyWhitespaceAndArrayArguments()
    {
        var source = $$"""
            using System;
            using Filin;

            namespace Sample;

            public sealed record StateA;
            public sealed record StateB;
            public sealed record StateFrom;
            public sealed record StateEdge;
            public sealed record StateEmpty;
            public sealed record StateMissing;

            {{Projector("ProjectorA", "StateA", "[QueryTagParameters(\"course\", \"student\")]\n[QueryTagParameters(1, \"teacher\", From = \"mentor\")]")}}

            {{Projector("ProjectorB", "StateB", "[QueryTagParameters(\"course\", \"room\")]")}}

            {{Projector("ProjectorFrom", "StateFrom", "[QueryTagParameters(\"first\", From = \"  mapped  \")]\n[QueryTagParameters(\"second\", From = \" \")]\n[QueryTagParameters(3, \"third\", \"fourth\", From = \"\")]")}}

            {{Projector("ProjectorEdge", "StateEdge", "[QueryTagParameters(\"valid\", null, \"  \")]")}}

            {{Projector("ProjectorEmpty", "StateEmpty", "[QueryTagParameters(1)]")}}
            """;
        var compilation = GeneratorHarness.CreateCompilation(source);
        var errors = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();

        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors.Select(static diagnostic => diagnostic.ToString())));

        var index = CreateIndex(compilation);
        var stateA = GetType(compilation, "Sample.StateA");
        var stateB = GetType(compilation, "Sample.StateB");
        var stateFrom = GetType(compilation, "Sample.StateFrom");
        var stateEdge = GetType(compilation, "Sample.StateEdge");
        var stateEmpty = GetType(compilation, "Sample.StateEmpty");
        var stateMissing = GetType(compilation, "Sample.StateMissing");

        Assert.True(index.TryGetSourceTags(stateA, out var tagsA));
        Assert.Equal(["course", "mentor", "student"], tagsA);
        Assert.True(index.TryGetSourceTags(stateB, out var tagsB));
        Assert.Equal(["course", "room"], tagsB);
        Assert.True(index.TryGetSourceTags(stateFrom, out var tagsFrom));
        Assert.Equal(["fourth", "mapped", "second", "third"], tagsFrom);
        Assert.True(index.TryGetSourceTags(stateEdge, out var tagsEdge));
        Assert.Equal(["valid"], tagsEdge);
        Assert.True(index.TryGetSourceTags(stateEmpty, out var tagsEmpty));
        Assert.Empty(tagsEmpty);
        Assert.False(index.TryGetSourceTags(stateMissing, out _));

        Assert.Empty(index.GetReplacementTags([stateA], isDynamic: false, currentTag: "course"));
        Assert.Equal(
            ["mentor", "room", "student"],
            index.GetReplacementTags([stateA, stateB], isDynamic: true, currentTag: "course"));
        Assert.Equal(
            ["course", "room", "student"],
            index.GetReplacementTags([stateA, stateB], isDynamic: true, currentTag: "mentor"));
        Assert.Empty(index.GetReplacementTags([stateMissing], isDynamic: true, currentTag: "missing"));
        Assert.Empty(index.GetReplacementTags([stateEmpty], isDynamic: true, currentTag: "missing"));
    }

    [Fact]
    public void ParameterlessQueryTagParametersAttribute_ProducesNoSourceTags()
    {
        var source = $$"""
            using System;
            using Filin;

            namespace Sample;

            [AttributeUsage(AttributeTargets.Class)]
            public sealed class EmptyParamsAttribute : Attribute;

            public sealed record StateEmpty;

            {{Projector("EmptyProjector", "StateEmpty", "[EmptyParams]")}}
            """;
        var compilation = GeneratorHarness.CreateCompilation(source);
        var errors = compilation
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();

        Assert.True(errors.Length == 0, string.Join(Environment.NewLine, errors.Select(static diagnostic => diagnostic.ToString())));

        var projectorInterface = GetType(compilation, "Filin.IProjector`1");
        var emptyParamsAttribute = GetType(compilation, "Sample.EmptyParamsAttribute");
        var index = ProjectorTagIndex.Create(compilation, projectorInterface, emptyParamsAttribute);
        var stateEmpty = GetType(compilation, "Sample.StateEmpty");

        Assert.True(index.TryGetSourceTags(stateEmpty, out var tags));
        Assert.Empty(tags);
    }

    static ProjectorTagIndex CreateIndex(Compilation compilation) =>
        ProjectorTagIndex.Create(
            compilation,
            GetType(compilation, "Filin.IProjector`1"),
            GetType(compilation, "Filin.QueryTagParametersAttribute"));

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");

    static string Projector(string className, string stateName, string attributes) => $$"""
        {{attributes}}
        public sealed class {{className}} : IProjector<{{stateName}}>
        {
            public static ProjectorId ProjectorId => new("{{className}}");
            public static bool InMemoryOnly => false;
            public static ProjectionId GetProjectionId(Tags tags) => throw new NotImplementedException();
            public static DcbQuery GetQuery(Tags tags) => throw new NotImplementedException();
            public static {{stateName}} Project(DcbEventSequenced domainEvent) => throw new NotImplementedException();
            public static {{stateName}} Project(DcbEventSequenced domainEvent, {{stateName}} state) => throw new NotImplementedException();
        }
        """;
}
