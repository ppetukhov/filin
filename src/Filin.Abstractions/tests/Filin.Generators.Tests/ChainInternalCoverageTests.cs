using System.Collections;
using System.Collections.Immutable;
using System.Reflection;
using System.Text;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators.Tests;

public sealed class ChainInternalCoverageTests
{
    const string AttributeFixtureSource = """
        using System;
        using Filin;

        namespace Sample;

        [AttributeUsage(AttributeTargets.All)]
        public sealed class ArgsAttribute(string text, int number) : Attribute;

        [AttributeUsage(AttributeTargets.All)]
        public sealed class TypeArgsAttribute(Type? type) : Attribute;

        [AttributeUsage(AttributeTargets.All)]
        public sealed class MarkerAttribute : Attribute;

        [AttributeUsage(AttributeTargets.All)]
        public sealed class NamedOnlyAttribute : Attribute
        {
            public string? Value { get; set; }
        }

        [Args("value", 5)]
        public sealed class WithArgs;

        [TypeArgs(typeof(int[]))]
        public sealed class WithArrayType;

        [TypeArgs(typeof(int))]
        public sealed class WithIntType;

        [Marker]
        public sealed class WithMarker;

        [NamedOnly(Value = "x")]
        public sealed class WithNamedOnly;

        [Obsolete]
        public sealed class WithObsolete;
        """;

    const string FallbackTagSource = """
        using System;
        using Filin;

        namespace Sample;

        public sealed record CopyState;

        [Projector("CopyProjector")]
        [QueryEventTypes("CopyLent")]
        [QueryTagParameters("copy")]
        public sealed partial class CopyProjector : IProjector<CopyState>;

        public sealed record LoanState
        {
            public CopyState? Copy { get; init; }
        }

        [ChainedProjector("LoanProjector")]
        [ChainStage(1, typeof(CopyProjector), nameof(LoanState.Copy))]
        [ChainStageTag(1, "copy")]
        public sealed partial class LoanProjector : IChainedProjector<LoanState>;
        """;

    static readonly Assembly GeneratorAssembly = typeof(EventTypeCatalog).Assembly;

    static Type CodeGeneratorType => GeneratorAssembly.GetType("Filin.Generators.CodeGenerator", throwOnError: true)!;

    static Type ChainParserType => CodeGeneratorType.GetNestedType("ChainParser", BindingFlags.NonPublic)!;

    static Type ChainEmitterType => CodeGeneratorType.GetNestedType("ChainEmitter", BindingFlags.NonPublic)!;

    [Fact]
    public void QueryValuesAndArgumentHelpers_HandleEdgeAttributeData()
    {
        var compilation = GeneratorHarness.CreateCompilation(AttributeFixtureSource);
        var withArgs = GetAttributeData(compilation, "Sample.WithArgs");
        var namedOnly = GetAttributeData(compilation, "Sample.WithNamedOnly");
        var obsolete = GetAttributeData(compilation, "Sample.WithObsolete");
        var stub = new StubAttributeData();
        var readQueryValues = GetStaticMethod(ChainParserType, "ReadQueryValues");
        var getTypeArgument = GetStaticMethod(ChainParserType, "GetConstructorTypeArgument");
        var getIntArgument = GetStaticMethod(ChainParserType, "GetConstructorIntArgument");
        var getStringArgument = GetStaticMethod(ChainParserType, "GetConstructorStringArgument");

        var emptyResult = readQueryValues.Invoke(null, [stub])!;
        Assert.Equal(0, GetTupleItem(emptyResult, 1));
        Assert.Empty(((IEnumerable)GetTupleItem(emptyResult, 2)!).Cast<object>());
        Assert.False((bool)GetTupleItem(emptyResult, 3)!);

        var nonArrayResult = readQueryValues.Invoke(null, [withArgs])!;
        Assert.Equal(0, GetTupleItem(nonArrayResult, 1));
        Assert.Empty(((IEnumerable)GetTupleItem(nonArrayResult, 2)!).Cast<object>());
        Assert.False((bool)GetTupleItem(nonArrayResult, 3)!);

        Assert.Null(getTypeArgument.Invoke(null, [stub, 0]));
        var arrayTypeResult = getTypeArgument.Invoke(null, [GetAttributeData(compilation, "Sample.WithArrayType"), 0]);
        Assert.Null(arrayTypeResult);
        var intTypeResult = getTypeArgument.Invoke(null, [GetAttributeData(compilation, "Sample.WithIntType"), 0]);
        Assert.NotNull(intTypeResult);

        Assert.Equal(9, (int)getIntArgument.Invoke(null, [stub, 0, 9])!);
        Assert.Equal(9, (int)getIntArgument.Invoke(null, [withArgs, 0, 9])!);
        Assert.Equal(5, (int)getIntArgument.Invoke(null, [withArgs, 1, 9])!);

        Assert.Null(getStringArgument.Invoke(null, [stub, 0]));
        Assert.Equal("value", (string?)getStringArgument.Invoke(null, [withArgs, 0]));
        Assert.Null(getStringArgument.Invoke(null, [withArgs, 1]));

        var location = (Location)GetStaticMethod(ChainParserType, "GetAttributeLocation")
            .Invoke(null, [stub, TestContext.Current.CancellationToken])!;
        Assert.Equal(LocationKind.None, location.Kind);

        var fallback = Location.None;
        var constructorLocation = GetStaticMethod(ChainParserType, "GetConstructorArgumentLocation");
        Assert.Equal(LocationKind.None, ((Location)constructorLocation.Invoke(null, [stub, 0, fallback, TestContext.Current.CancellationToken])!).Kind);
        Assert.Equal(LocationKind.None, ((Location)constructorLocation.Invoke(null, [namedOnly, 0, fallback, TestContext.Current.CancellationToken])!).Kind);
        Assert.Equal(LocationKind.None, ((Location)constructorLocation.Invoke(null, [obsolete, 0, fallback, TestContext.Current.CancellationToken])!).Kind);

        var namedLocation = GetStaticMethod(ChainParserType, "GetNamedArgumentLocation");
        Assert.Equal(LocationKind.None, ((Location)namedLocation.Invoke(null, [stub, "FromStage", fallback, TestContext.Current.CancellationToken])!).Kind);
        Assert.Equal(LocationKind.None, ((Location)namedLocation.Invoke(null, [namedOnly, "Other", fallback, TestContext.Current.CancellationToken])!).Kind);
        var foundNamedLocation = (Location)namedLocation.Invoke(null, [namedOnly, "Value", fallback, TestContext.Current.CancellationToken])!;
        Assert.NotEqual(LocationKind.None, foundNamedLocation.Kind);

        var findAttribute = GetStaticMethod(ChainParserType, "FindAttribute");
        ImmutableArray<AttributeData> attributes = [stub];
        Assert.Null(findAttribute.Invoke(null, [attributes, "Filin.ChainedProjectorAttribute"]));

        var typeLocation = (Location)GetStaticMethod(ChainParserType, "GetTypeLocation")
            .Invoke(null, [compilation.GetTypeByMetadataName("Filin.ProjectorAttribute")])!;
        Assert.Equal(LocationKind.None, typeLocation.Kind);
    }

    [Fact]
    public void IsSupportedScalarType_RejectsPointersAndFunctionPointers()
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var compilation = CSharpCompilation.Create(
            "UnsafeTypes",
            [CSharpSyntaxTree.ParseText(
                "unsafe class PointerHolder { public int* Pointer; public delegate*<void> FunctionPointer; }",
                parseOptions,
                cancellationToken: TestContext.Current.CancellationToken)],
            GeneratorHarness.MetadataReferences,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        var holder = compilation.GetTypeByMetadataName("PointerHolder")
            ?? throw new InvalidOperationException("PointerHolder was not found.");
        var pointerType = holder.GetMembers("Pointer").OfType<IFieldSymbol>().Single().Type;
        var functionPointerType = holder.GetMembers("FunctionPointer").OfType<IFieldSymbol>().Single().Type;
        var isSupportedScalarType = GetStaticMethod(ChainParserType, "IsSupportedScalarType");

        Assert.IsAssignableFrom<IPointerTypeSymbol>(pointerType);
        Assert.IsAssignableFrom<IFunctionPointerTypeSymbol>(functionPointerType);
        Assert.False((bool)isSupportedScalarType.Invoke(null, [pointerType])!);
        Assert.False((bool)isSupportedScalarType.Invoke(null, [functionPointerType])!);
    }

    [Fact]
    public void ParseTagSources_WhenDefinitionsDictionaryMissesProjector_ReadsDefinition()
    {
        var compilation = GeneratorHarness.CreateCompilation(FallbackTagSource);
        var targetType = GetType(compilation, "Sample.LoanProjector");
        var projectorType = GetType(compilation, "Sample.CopyProjector");
        var stageStateType = GetType(compilation, "Sample.CopyState");
        var rawStageType = ChainParserType.GetNestedType("RawStage", BindingFlags.NonPublic)!;
        var rawStage = Activator.CreateInstance(
            rawStageType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [1, 1, projectorType, null, stageStateType, null, "Copy", false, true, Location.None],
            culture: null)!;
        var declaredStagesType = typeof(Dictionary<,>).MakeGenericType(typeof(int), rawStageType);
        var declaredStages = (IDictionary)Activator.CreateInstance(declaredStagesType)!;
        declaredStages.Add(1, rawStage);
        var stageQueryDefinitionType = ChainParserType.GetNestedType("StageQueryDefinition", BindingFlags.NonPublic)!;
        var queryDefinitionsType = typeof(Dictionary<,>).MakeGenericType(typeof(INamedTypeSymbol), stageQueryDefinitionType);
        var queryDefinitions = Activator.CreateInstance(queryDefinitionsType)!;
        var rawStages = CreateImmutableArray(rawStageType, rawStage);
        var diagnostics = typeof(ImmutableArray)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(static method =>
                method.Name == "CreateBuilder" &&
                method.IsGenericMethodDefinition &&
                method.GetParameters().Length == 0)
            .MakeGenericMethod(typeof(Diagnostic))
            .Invoke(null, null)!;

        var result = GetStaticMethod(ChainParserType, "ParseTagSources").Invoke(
            null,
            [
                targetType,
                rawStages,
                declaredStages,
                queryDefinitions,
                GetType(compilation, "Filin.ChainStageTagAttribute"),
                GetType(compilation, "Filin.QueryEventTypesAttribute"),
                GetType(compilation, "Filin.QueryTagsAttribute"),
                GetType(compilation, "Filin.QueryTagParametersAttribute"),
                "Sample.LoanProjector",
                diagnostics,
                TestContext.Current.CancellationToken
            ])!;

        Assert.Single(((IEnumerable)result).Cast<object>());
    }

    [Fact]
    public void ChainEmitter_HandlesUnmappedQueryParametersAndNullableCollectionValueType()
    {
        var statements = new List<StatementSyntax>();
        var valueTypeInfoType = CodeGeneratorType.GetNestedType("ChainValueTypeInfo", BindingFlags.NonPublic)!;
        var valueType = Activator.CreateInstance(
            valueTypeInfoType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [true, true, false, false, false, false],
            culture: null)!;
        var tagSourceType = CodeGeneratorType.GetNestedType("ChainTagSourceModel", BindingFlags.NonPublic)!;
        var tagSourceKindType = CodeGeneratorType.GetNestedType("ChainTagSourceKind", BindingFlags.NonPublic)!;
        var tagSource = Activator.CreateInstance(
            tagSourceType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [
                "member",
                Enum.Parse(tagSourceKindType, "DerivedCollection"),
                null,
                1,
                "Copy",
                "Values",
                valueType
            ],
            culture: null)!;

        GetStaticMethod(ChainEmitterType, "AppendDerivedProperty").Invoke(
            null,
            [statements, tagSource, 0, "chainValues0", SyntaxFactory.IdentifierName("source")]);

        Assert.Single(statements);
        Assert.IsType<IfStatementSyntax>(statements[0]);

        var itemType = CodeGeneratorType.GetNestedType("ChainQueryItemModel", BindingFlags.NonPublic)!;
        var fanOutItem = Activator.CreateInstance(
            itemType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [ImmutableArray.Create("CopyLent"), ImmutableArray<string>.Empty, ImmutableArray.Create("copy"), true],
            culture: null)!;
        var plainItem = Activator.CreateInstance(
            itemType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [ImmutableArray.Create("CopyLent"), ImmutableArray<string>.Empty, ImmutableArray.Create("copy"), false],
            culture: null)!;
        var appendItemStatements = GetStaticMethod(ChainEmitterType, "AppendQueryItemStatements");
        var emptySourceIndex = new Dictionary<string, int>(StringComparer.Ordinal);

        var targetStatements = new List<StatementSyntax>();
        appendItemStatements.Invoke(null, [targetStatements, fanOutItem, 0, emptySourceIndex]);
        appendItemStatements.Invoke(null, [targetStatements, plainItem, 1, emptySourceIndex]);

        Assert.Empty(targetStatements);

        var localVar = GetStaticMethod(ChainEmitterType, "LocalVar");
        var exception = Assert.Throws<TargetInvocationException>(() =>
            localVar.Invoke(null, [SyntaxFactory.ParseExpression("left.right"), SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(1))]));

        Assert.IsType<InvalidOperationException>(exception.InnerException);
    }

    [Theory]
    [InlineData("IChainedProjector")]
    [InlineData("ChainStage")]
    [InlineData("ChainStageTag")]
    [InlineData("QueryEventTypes")]
    [InlineData("QueryTags")]
    [InlineData("QueryTagParameters")]
    public void ParseChainedProjectors_WhenFilinTypeIsMissing_ReturnsInvalidDescriptor(string missingType)
    {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Preview);
        var source = CreateMinimalFilinSource(missingType);
        var references = GeneratorHarness.MetadataReferences
            .Where(static reference =>
                reference is not PortableExecutableReference { FilePath: string path } ||
                !string.Equals(Path.GetFileName(path), "Filin.Abstractions.dll", StringComparison.OrdinalIgnoreCase));
        var compilation = CSharpCompilation.Create(
            "MinimalChainCoverage",
            [CSharpSyntaxTree.ParseText(source, parseOptions, cancellationToken: TestContext.Current.CancellationToken)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: [new CodeGenerator().AsSourceGenerator()],
            parseOptions: parseOptions);
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _, TestContext.Current.CancellationToken);
        var runResult = driver.GetRunResult();

        Assert.Null(runResult.Results.Single().Exception);
        Assert.DoesNotContain(runResult.GeneratedTrees, static tree => tree.FilePath.EndsWith("Chains.g.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidateCompositeStateType_WithMetadataStateType_UsesDescriptorLocation()
    {
        var compilation = GeneratorHarness.CreateCompilation("namespace Sample; public sealed class Target;");
        var targetType = GetType(compilation, "Sample.Target");
        var metadataStateType = GetType(compilation, "Filin.ProjectorAttribute");
        var diagnostics = typeof(ImmutableArray)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(static method =>
                method.Name == "CreateBuilder" &&
                method.IsGenericMethodDefinition &&
                method.GetParameters().Length == 0)
            .MakeGenericMethod(typeof(Diagnostic))
            .Invoke(null, null)!;

        GetStaticMethod(ChainParserType, "ValidateCompositeStateType").Invoke(
            null,
            [
                metadataStateType,
                targetType,
                compilation,
                Location.None,
                "Display",
                diagnostics
            ]);

        var count = (int)diagnostics.GetType().GetProperty("Count")!.GetValue(diagnostics)!;
        Assert.Equal(1, count);
    }

    [Fact]
    public void TryAnalyzeValueType_WithUnknownTypeSymbol_ReturnsFalse()
    {
        var proxy = StubTypeSymbolProxy.Create();
        object?[] arguments = [proxy, null];

        var supported = (bool)GetStaticMethod(ChainParserType, "TryAnalyzeValueType").Invoke(null, arguments)!;

        Assert.False(supported);
    }

    [Fact]
    public void ChainEmitter_UsesTagParameterFallback_WhenCommandTagNameIsMissing()
    {
        var compilation = GeneratorHarness.CreateCompilation("namespace Sample; public sealed record LoanState;");
        var stateSymbol = GetType(compilation, "Sample.LoanState");
        var objectSpecType = GeneratorAssembly.GetType("Filin.Generators.Specs.ObjectSpec", throwOnError: true)!;
        var stateSpec = Activator.CreateInstance(
            objectSpecType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [stateSymbol],
            culture: null)!;
        var valueTypeInfoType = CodeGeneratorType.GetNestedType("ChainValueTypeInfo", BindingFlags.NonPublic)!;
        var valueType = Activator.CreateInstance(
            valueTypeInfoType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [false, false, true, false, false, false],
            culture: null)!;
        var tagSourceType = CodeGeneratorType.GetNestedType("ChainTagSourceModel", BindingFlags.NonPublic)!;
        var tagSourceKindType = CodeGeneratorType.GetNestedType("ChainTagSourceKind", BindingFlags.NonPublic)!;
        var tagSource = Activator.CreateInstance(
            tagSourceType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [
                "copy",
                Enum.Parse(tagSourceKindType, "Command"),
                null,
                0,
                null,
                null,
                valueType
            ],
            culture: null)!;
        var itemType = CodeGeneratorType.GetNestedType("ChainQueryItemModel", BindingFlags.NonPublic)!;
        var stageModelType = CodeGeneratorType.GetNestedType("ChainStageModel", BindingFlags.NonPublic)!;
        var stageModel = Activator.CreateInstance(
            stageModelType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [
                1,
                stateSpec,
                stateSpec,
                "Copy",
                true,
                false,
                ImmutableArray.Create("copy"),
                EmptyImmutableArray(itemType),
                ImmutableArray.Create("CopyLent"),
                false,
                true,
                CreateImmutableArray(tagSourceType, tagSource)
            ],
            culture: null)!;
        var descriptorType = CodeGeneratorType.GetNestedType("ChainDescriptor", BindingFlags.NonPublic)!;
        var descriptor = Activator.CreateInstance(
            descriptorType,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            [
                stateSpec,
                "LoanProjector",
                "LoanProjector",
                0u,
                stateSpec,
                CreateImmutableArray(stageModelType, stageModel),
                ImmutableArray<Diagnostic>.Empty,
                true
            ],
            culture: null)!;

        var projectionIdMethod = (MethodDeclarationSyntax)GetStaticMethod(ChainEmitterType, "BuildGetProjectionId")
            .Invoke(null, [descriptor])!;
        var stageBuilderMethod = (MethodDeclarationSyntax)GetStaticMethod(ChainEmitterType, "BuildStageBuilder")
            .Invoke(null, [descriptor, stageModel])!;

        Assert.Contains("\"copy\"", projectionIdMethod.ToString(), StringComparison.Ordinal);
        Assert.Contains("\"copy\"", stageBuilderMethod.ToString(), StringComparison.Ordinal);
    }

    static string CreateMinimalFilinSource(string missingType)
    {
        var builder = new StringBuilder();
        builder.AppendLine("using System;");
        builder.AppendLine("namespace Filin");
        builder.AppendLine("{");
        builder.AppendLine("    public interface IDecider<TCommand, TState> { }");
        builder.AppendLine("    public interface IWithQueryTags { }");
        builder.AppendLine("    public interface IProjector<TState> where TState : notnull { }");

        if (!string.Equals(missingType, "IChainedProjector", StringComparison.Ordinal))
        {
            builder.AppendLine("    public interface IChainedProjector<TState> where TState : notnull { }");
        }

        builder.AppendLine("    public sealed class ChainedProjectorAttribute(string name, uint version = 0) : Attribute { public string Name => name; public uint Version => version; }");

        if (!string.Equals(missingType, "ChainStage", StringComparison.Ordinal))
        {
            builder.AppendLine("    public sealed class ChainStageAttribute(int stage, Type projectorType, string stateProperty) : Attribute { }");
        }

        if (!string.Equals(missingType, "ChainStageTag", StringComparison.Ordinal))
        {
            builder.AppendLine("    public sealed class ChainStageTagAttribute(int stage, string tagParameter) : Attribute { }");
        }

        if (!string.Equals(missingType, "QueryEventTypes", StringComparison.Ordinal))
        {
            builder.AppendLine("    public sealed class QueryEventTypesAttribute(int queryId, params string[] eventTypes) : Attribute { }");
        }

        if (!string.Equals(missingType, "QueryTags", StringComparison.Ordinal))
        {
            builder.AppendLine("    public sealed class QueryTagsAttribute(int queryId, params string[] eventTags) : Attribute { }");
        }

        if (!string.Equals(missingType, "QueryTagParameters", StringComparison.Ordinal))
        {
            builder.AppendLine("    public sealed class QueryTagParametersAttribute(int queryId, params string[] tagParameters) : Attribute { }");
        }

        builder.AppendLine("}");
        builder.AppendLine("namespace Sample");
        builder.AppendLine("{");
        builder.AppendLine("    [Filin.ChainedProjector(\"Descriptor\")]");
        builder.AppendLine("    public sealed partial class Descriptor { }");
        builder.AppendLine("}");

        return builder.ToString();
    }

    static object EmptyImmutableArray(Type elementType)
    {
        var arrayType = typeof(ImmutableArray<>).MakeGenericType(elementType);
        var field = arrayType.GetField("Empty", BindingFlags.Public | BindingFlags.Static);

        if (field is not null)
        {
            return field.GetValue(null)!;
        }

        return arrayType.GetProperty("Empty", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
    }

    static INamedTypeSymbol GetType(Compilation compilation, string metadataName) =>
        compilation.GetTypeByMetadataName(metadataName)
        ?? throw new InvalidOperationException($"Type '{metadataName}' was not found.");

    static AttributeData GetAttributeData(Compilation compilation, string metadataName) =>
        GetType(compilation, metadataName).GetAttributes().Single();

    static MethodInfo GetStaticMethod(Type type, string name) =>
        type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException($"Method '{name}' was not found on '{type}'.");

    static object? GetTupleItem(object tuple, int index) =>
        tuple.GetType().GetField("Item" + index.ToString(System.Globalization.CultureInfo.InvariantCulture))!.GetValue(tuple);

    static object CreateImmutableArray(Type elementType, object? item)
    {
        var array = Array.CreateInstance(elementType, 1);
        array.SetValue(item, 0);
        var method = typeof(ImmutableArray)
            .GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(static candidate =>
                candidate.Name == "CreateRange" &&
                candidate.IsGenericMethodDefinition &&
                candidate.GetParameters().Length == 1 &&
                candidate.GetParameters()[0].ParameterType.IsGenericType &&
                candidate.GetParameters()[0].ParameterType.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return method.MakeGenericMethod(elementType).Invoke(null, [array])!;
    }

    public class StubTypeSymbolProxy : DispatchProxy
    {
        public static ITypeSymbol Create() => Create<ITypeSymbol, StubTypeSymbolProxy>();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.ReturnType.IsValueType == true
                ? Activator.CreateInstance(targetMethod.ReturnType)
                : null;
    }

    sealed class StubAttributeData : AttributeData
    {
        protected override INamedTypeSymbol? CommonAttributeClass => null;

        protected override IMethodSymbol? CommonAttributeConstructor => null;

        protected override ImmutableArray<TypedConstant> CommonConstructorArguments => ImmutableArray<TypedConstant>.Empty;

        protected override ImmutableArray<KeyValuePair<string, TypedConstant>> CommonNamedArguments => ImmutableArray<KeyValuePair<string, TypedConstant>>.Empty;

        protected override SyntaxReference? CommonApplicationSyntaxReference => null;
    }
}
