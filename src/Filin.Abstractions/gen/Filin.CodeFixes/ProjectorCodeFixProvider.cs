using System.Collections.Immutable;
using System.Composition;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN203</c> and <c>FILIN204</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(ProjectorCodeFixProvider)), Shared]
public sealed class ProjectorCodeFixProvider : CodeFixProvider
{
    internal const string AddProjectorAttributeEquivalenceKey = "AddProjectorAttribute";
    internal const string RemoveProjectorAttributeEquivalenceKey = "RemoveProjectorAttribute";
    internal const string ImplementProjectorInterfaceEquivalenceKeyPrefix = "ImplementProjectorInterface:";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.MissingProjectorAttributeId, DiagnosticDescriptors.MissingProjectorInterfaceId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];

        if (diagnostic.Id == DiagnosticDescriptors.MissingProjectorAttributeId)
        {
            if (root.FindNode(context.Span, getInnermostNodeForTie: true).FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration)
            {
                return;
            }

            var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            var isChained = semanticModel is not null &&
                semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is INamedTypeSymbol typeSymbol &&
                ImplementsChainedProjector(typeSymbol, semanticModel.Compilation);

            context.RegisterCodeFix(
                CodeAction.Create(
                    isChained ? Localization.AddChainedProjectorAttributeTitle : Localization.AddProjectorAttributeTitle,
                    cancellationToken => AddProjectorAttributeAsync(context.Document, declaration, isChained, cancellationToken),
                    AddProjectorAttributeEquivalenceKey),
                diagnostic);

            return;
        }

        if (diagnostic.Id == DiagnosticDescriptors.MissingProjectorInterfaceId)
        {
            await RegisterMissingProjectorInterfaceCodeFixesAsync(context, root, diagnostic).ConfigureAwait(false);
        }
    }

    static async Task RegisterMissingProjectorInterfaceCodeFixesAsync(
        CodeFixContext context,
        SyntaxNode root,
        Diagnostic diagnostic)
    {
        if (root.FindNode(context.Span, getInnermostNodeForTie: true).FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            attribute.Parent is not AttributeListSyntax attributeList ||
            attributeList.Parent is not TypeDeclarationSyntax declaration)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
        var isChained = semanticModel is not null && IsChainedProjectorAttribute(semanticModel, attribute, context.CancellationToken);

        context.RegisterCodeFix(
            CodeAction.Create(
                isChained ? Localization.RemoveChainedProjectorAttributeTitle : Localization.RemoveProjectorAttributeTitle,
                cancellationToken => RemoveProjectorAttributeAsync(context.Document, declaration, attributeList, attribute, cancellationToken),
                RemoveProjectorAttributeEquivalenceKey),
            diagnostic);

        if (semanticModel is null ||
            semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol typeSymbol)
        {
            return;
        }

        foreach (var stateType in FindProjectorInterfaceCandidates(typeSymbol, semanticModel.Compilation))
        {
            var stateDisplayName = stateType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            var equivalenceKey = ImplementProjectorInterfaceEquivalenceKeyPrefix +
                stateType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            context.RegisterCodeFix(
                CodeAction.Create(
                    isChained
                        ? Localization.GetImplementChainedProjectorInterfaceTitle(stateDisplayName)
                        : Localization.GetImplementProjectorInterfaceTitle(stateDisplayName),
                    cancellationToken => ImplementProjectorInterfaceAsync(context.Document, declaration, stateType, isChained, cancellationToken),
                    equivalenceKey),
                diagnostic);
        }
    }

    static bool ImplementsChainedProjector(INamedTypeSymbol typeSymbol, Compilation compilation)
    {
        var chainedProjectorInterface = compilation.GetTypeByMetadataName("Filin.IChainedProjector`1");

        return chainedProjectorInterface is not null &&
            typeSymbol.AllInterfaces.Any(implementedInterface =>
                SymbolEqualityComparer.Default.Equals(implementedInterface.OriginalDefinition, chainedProjectorInterface));
    }

    static bool IsChainedProjectorAttribute(SemanticModel semanticModel, AttributeSyntax attribute, CancellationToken cancellationToken)
    {
        if (semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is IMethodSymbol constructor &&
            constructor.ContainingType is { } attributeType)
        {
            return string.Equals(attributeType.ToDisplayString(), "Filin.ChainedProjectorAttribute", StringComparison.Ordinal);
        }

        return attribute.Name.ToString().Contains("ChainedProjector", StringComparison.Ordinal);
    }

    static async Task<Document> AddProjectorAttributeAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        bool chained,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || semanticModel is null)
        {
            return document;
        }

        var attributeName = GetAttributeName(semanticModel, declaration, chained);
        var typeName = semanticModel.GetDeclaredSymbol(declaration, cancellationToken) is INamedTypeSymbol typeSymbol
            ? typeSymbol.Name
            : declaration.Identifier.ValueText;
        var projectorName = GetProjectorName(typeName);
        var attributeList = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Attribute(
                        SyntaxFactory.ParseName(attributeName),
                        SyntaxFactory.AttributeArgumentList(
                            SyntaxFactory.SingletonSeparatedList(
                                SyntaxFactory.AttributeArgument(
                                    SyntaxFactory.LiteralExpression(
                                        SyntaxKind.StringLiteralExpression,
                                        SyntaxFactory.Literal(projectorName))))))))
            .WithTrailingTrivia(SyntaxFactory.ElasticCarriageReturnLineFeed);
        var updatedDeclaration = declaration;

        if (declaration.AttributeLists.Count == 0)
        {
            attributeList = attributeList.WithLeadingTrivia(declaration.GetLeadingTrivia());
            updatedDeclaration = updatedDeclaration.WithLeadingTrivia();
        }

        updatedDeclaration = updatedDeclaration
            .AddAttributeLists(attributeList)
            .WithAdditionalAnnotations(Formatter.Annotation);

        var newRoot = root.ReplaceNode(declaration, updatedDeclaration);

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> RemoveProjectorAttributeAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        AttributeListSyntax attributeList,
        AttributeSyntax attribute,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        SyntaxNode newRoot;

        if (attributeList.Attributes.Count == 1)
        {
            var updatedDeclaration = declaration.WithAttributeLists(declaration.AttributeLists.Remove(attributeList));

            if (declaration.AttributeLists.Count > 0 && declaration.AttributeLists[0] == attributeList)
            {
                updatedDeclaration = updatedDeclaration.WithLeadingTrivia(attributeList.GetLeadingTrivia());
            }

            updatedDeclaration = updatedDeclaration.WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(declaration, updatedDeclaration);
        }
        else
        {
            var updatedAttributeList = attributeList
                .WithAttributes(attributeList.Attributes.Remove(attribute))
                .WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(attributeList, updatedAttributeList);
        }

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> ImplementProjectorInterfaceAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        ITypeSymbol stateType,
        bool chained,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || semanticModel is null)
        {
            return document;
        }

        var interfaceName = GetProjectorInterfaceName(semanticModel, declaration.SpanStart, stateType, chained);
        var baseType = SyntaxFactory.SimpleBaseType(SyntaxFactory.ParseTypeName(interfaceName));
        var updatedDeclaration = declaration;
        BaseListSyntax baseList;

        if (declaration.BaseList is null)
        {
            var anchorToken = !declaration.OpenBraceToken.IsKind(SyntaxKind.None)
                ? declaration.OpenBraceToken
                : declaration.SemicolonToken;
            var previousToken = anchorToken.GetPreviousToken();
            var trailingTrivia = previousToken.RawKind == 0 ? default : previousToken.TrailingTrivia;

            baseList = SyntaxFactory.BaseList(SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(baseType))
                .WithLeadingTrivia(SyntaxFactory.Space)
                .WithTrailingTrivia(trailingTrivia);

            if (previousToken.RawKind != 0)
            {
                updatedDeclaration = updatedDeclaration.ReplaceToken(
                    previousToken,
                    previousToken.WithTrailingTrivia());
            }
        }
        else
        {
            baseList = declaration.BaseList.WithTypes(declaration.BaseList.Types.Add(baseType));
        }

        updatedDeclaration = updatedDeclaration
            .WithBaseList(baseList)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var newRoot = root.ReplaceNode(declaration, updatedDeclaration);

        return document.WithSyntaxRoot(newRoot);
    }

    internal static List<ITypeSymbol> FindProjectorInterfaceCandidates(
        INamedTypeSymbol projectorTypeSymbol,
        Compilation compilation)
    {
        var candidates = new List<ITypeSymbol>();
        var dcbEventSequencedType = compilation.GetTypeByMetadataName("Filin.DcbEventSequenced");

        if (dcbEventSequencedType is null)
        {
            return candidates;
        }

        var methods = projectorTypeSymbol
            .GetMembers("Project")
            .OfType<IMethodSymbol>()
            .Where(method => IsValidProjectMethod(method, dcbEventSequencedType));

        foreach (var method in methods)
        {
            if (method.Parameters.Length == 1)
            {
                TryAddCandidate(method.ReturnType, candidates);
            }
            else if (SymbolEqualityComparer.Default.Equals(method.Parameters[1].Type, method.ReturnType))
            {
                TryAddCandidate(method.ReturnType, candidates);
            }
        }

        return
        [
            .. candidates.OrderBy(static candidate => candidate.ToDisplayString(), StringComparer.Ordinal)
        ];
    }

    static bool IsValidProjectMethod(IMethodSymbol method, INamedTypeSymbol dcbEventSequencedType) =>
        method.IsStatic &&
        method.DeclaredAccessibility == Accessibility.Public &&
        !method.IsGenericMethod &&
        !method.ReturnsByRef &&
        !method.ReturnsByRefReadonly &&
        method.Parameters.Length is 1 or 2 &&
        method.Parameters.All(static parameter => parameter.RefKind == RefKind.None && !parameter.IsParams) &&
        SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, dcbEventSequencedType);

    static void TryAddCandidate(ITypeSymbol stateType, List<ITypeSymbol> candidates)
    {
        if (stateType.TypeKind == TypeKind.Error ||
            candidates.Any(candidate => SymbolEqualityComparer.Default.Equals(candidate, stateType)))
        {
            return;
        }

        candidates.Add(stateType);
    }

    internal static string GetProjectorName(string typeName)
    {
        const string projectorSuffix = "Projector";
        const string stateSuffix = "State";

        if (typeName.EndsWith(projectorSuffix, StringComparison.Ordinal))
        {
            typeName = typeName.Substring(0, typeName.Length - projectorSuffix.Length);
        }

        if (typeName.EndsWith(stateSuffix, StringComparison.Ordinal))
        {
            typeName = typeName.Substring(0, typeName.Length - stateSuffix.Length);
        }

        return typeName;
    }

    internal static string GetAttributeName(SemanticModel semanticModel, TypeDeclarationSyntax declaration) =>
        GetAttributeName(semanticModel, declaration, chained: false);

    internal static string GetAttributeName(SemanticModel semanticModel, TypeDeclarationSyntax declaration, bool chained)
    {
        var metadataName = chained ? "Filin.ChainedProjectorAttribute" : "Filin.ProjectorAttribute";
        var simpleName = chained ? "ChainedProjector" : "Projector";
        var attributeType = semanticModel.Compilation.GetTypeByMetadataName(metadataName);

        if (attributeType is null)
        {
            return "global::Filin." + simpleName;
        }

        var position = declaration.SpanStart;

        if (IsAttributeType(semanticModel, position, simpleName + "Attribute", attributeType))
        {
            return simpleName;
        }

        if (IsAttributeType(semanticModel, position, "Filin." + simpleName + "Attribute", attributeType))
        {
            return "Filin." + simpleName;
        }

        return "global::Filin." + simpleName;
    }

    static bool IsAttributeType(
        SemanticModel semanticModel,
        int position,
        string typeName,
        INamedTypeSymbol attributeType)
    {
        var type = semanticModel.GetSpeculativeTypeInfo(
            position,
            SyntaxFactory.ParseTypeName(typeName),
            SpeculativeBindingOption.BindAsTypeOrNamespace).Type;

        return SymbolEqualityComparer.Default.Equals(type, attributeType);
    }

    internal static string GetProjectorInterfaceName(
        SemanticModel semanticModel,
        int position,
        ITypeSymbol stateType) =>
        GetProjectorInterfaceName(semanticModel, position, stateType, chained: false);

    internal static string GetProjectorInterfaceName(
        SemanticModel semanticModel,
        int position,
        ITypeSymbol stateType,
        bool chained)
    {
        var metadataName = chained ? "Filin.IChainedProjector`1" : "Filin.IProjector`1";
        var interfaceName = chained ? "IChainedProjector" : "IProjector";
        var projectorType = semanticModel.Compilation.GetTypeByMetadataName(metadataName);
        var stateName = GetTypeName(semanticModel, position, stateType);

        if (projectorType is null)
        {
            return $"global::Filin.{interfaceName}<{stateName}>";
        }

        var shortName = $"{interfaceName}<{stateName}>";

        if (ResolvesToProjector(semanticModel, position, shortName, projectorType, stateType))
        {
            return shortName;
        }

        var qualifiedName = $"Filin.{interfaceName}<{stateName}>";

        if (ResolvesToProjector(semanticModel, position, qualifiedName, projectorType, stateType))
        {
            return qualifiedName;
        }

        return $"global::Filin.{interfaceName}<{stateName}>";
    }

    static string GetTypeName(SemanticModel semanticModel, int position, ITypeSymbol type)
    {
        var minimalName = type.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
        var resolvedType = semanticModel.GetSpeculativeTypeInfo(
            position,
            SyntaxFactory.ParseTypeName(minimalName),
            SpeculativeBindingOption.BindAsTypeOrNamespace).Type;

        if (SymbolEqualityComparer.Default.Equals(resolvedType, type))
        {
            return minimalName;
        }

        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    static bool ResolvesToProjector(
        SemanticModel semanticModel,
        int position,
        string typeName,
        INamedTypeSymbol projectorType,
        ITypeSymbol stateType)
    {
        var resolvedType = semanticModel.GetSpeculativeTypeInfo(
            position,
            SyntaxFactory.ParseTypeName(typeName),
            SpeculativeBindingOption.BindAsTypeOrNamespace).Type as INamedTypeSymbol;

        return resolvedType is not null &&
            SymbolEqualityComparer.Default.Equals(resolvedType.OriginalDefinition, projectorType) &&
            resolvedType.TypeArguments.Length == 1 &&
            SymbolEqualityComparer.Default.Equals(resolvedType.TypeArguments[0], stateType);
    }
}
