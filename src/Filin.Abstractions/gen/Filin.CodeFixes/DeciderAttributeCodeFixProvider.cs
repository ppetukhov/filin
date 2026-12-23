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
/// Provides code fixes for <c>FILIN002</c> and <c>FILIN003</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DeciderAttributeCodeFixProvider)), Shared]
public sealed class DeciderAttributeCodeFixProvider : CodeFixProvider
{
    internal const string AddDeciderAttributeEquivalenceKey = "AddDeciderAttribute";
    internal const string RemoveDeciderAttributeEquivalenceKey = "RemoveDeciderAttribute";
    internal const string ImplementDeciderInterfaceEquivalenceKeyPrefix = "ImplementDeciderInterface:";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.MissingDeciderAttributeId, DiagnosticDescriptors.MissingDeciderInterfaceId];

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

        if (diagnostic.Id == DiagnosticDescriptors.MissingDeciderAttributeId)
        {
            if (root.FindNode(context.Span, getInnermostNodeForTie: true).FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration)
            {
                return;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    Localization.AddDeciderAttributeTitle,
                    cancellationToken => AddDeciderAttributeAsync(context.Document, declaration, cancellationToken),
                    AddDeciderAttributeEquivalenceKey),
                diagnostic);

            return;
        }

        if (diagnostic.Id == DiagnosticDescriptors.MissingDeciderInterfaceId)
        {
            await RegisterMissingDeciderInterfaceCodeFixesAsync(context, root, diagnostic).ConfigureAwait(false);
        }
    }

    static async Task RegisterMissingDeciderInterfaceCodeFixesAsync(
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

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveDeciderAttributeTitle,
                cancellationToken => RemoveDeciderAttributeAsync(context.Document, declaration, attributeList, attribute, cancellationToken),
                RemoveDeciderAttributeEquivalenceKey),
            diagnostic);

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol typeSymbol)
        {
            return;
        }

        foreach (var (commandType, stateType) in FindDeciderInterfaceCandidates(typeSymbol, semanticModel.Compilation))
        {
            var commandDisplayName = commandType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            var stateDisplayName = stateType.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat);
            var equivalenceKey = ImplementDeciderInterfaceEquivalenceKeyPrefix +
                commandType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat) + "|" +
                stateType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

            context.RegisterCodeFix(
                CodeAction.Create(
                    Localization.GetImplementDeciderInterfaceTitle(commandDisplayName, stateDisplayName),
                    cancellationToken => ImplementDeciderInterfaceAsync(context.Document, declaration, commandType, stateType, cancellationToken),
                    equivalenceKey),
                diagnostic);
        }
    }

    static async Task<Document> AddDeciderAttributeAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || semanticModel is null)
        {
            return document;
        }

        var attributeName = GetAttributeName(semanticModel, declaration);
        var attributeList = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.Attribute(SyntaxFactory.ParseName(attributeName))))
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

    static async Task<Document> RemoveDeciderAttributeAsync(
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

    static async Task<Document> ImplementDeciderInterfaceAsync(
        Document document,
        TypeDeclarationSyntax declaration,
        ITypeSymbol commandType,
        ITypeSymbol stateType,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || semanticModel is null)
        {
            return document;
        }

        var interfaceName = GetDeciderInterfaceName(semanticModel, declaration.SpanStart, commandType, stateType);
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

    static List<(ITypeSymbol Command, ITypeSymbol State)> FindDeciderInterfaceCandidates(
        INamedTypeSymbol deciderTypeSymbol,
        Compilation compilation)
    {
        var candidates = new List<(ITypeSymbol Command, ITypeSymbol State)>();
        var commandInterfaceType = compilation.GetTypeByMetadataName("Filin.ICommand`1");
        var decideResultType = compilation.GetTypeByMetadataName("Filin.DecideResult");

        if (commandInterfaceType is null || decideResultType is null)
        {
            return candidates;
        }

        var methods = deciderTypeSymbol
            .GetMembers("Decide")
            .OfType<IMethodSymbol>()
            .Where(method => IsValidDecideMethod(method, decideResultType))
            .ToList();
        var twoParameterMethods = methods.Where(static method => method.Parameters.Length == 2).ToList();

        if (twoParameterMethods.Count > 0)
        {
            foreach (var method in twoParameterMethods)
            {
                var commandType = method.Parameters[0].Type;
                var stateType = method.Parameters[1].Type;

                if (SatisfiesICommandConstraint(commandType, stateType, commandInterfaceType))
                {
                    TryAddCandidate(commandType, stateType, candidates);
                }
            }
        }
        else
        {
            foreach (var method in methods.Where(static method => method.Parameters.Length == 1))
            {
                if (TryGetCommandState(method.Parameters[0].Type, commandInterfaceType, out var stateType))
                {
                    TryAddCandidate(method.Parameters[0].Type, stateType, candidates);
                }
            }
        }

        return
        [
            .. candidates
                .OrderBy(static candidate => candidate.Command.ToDisplayString(), StringComparer.Ordinal)
                .ThenBy(static candidate => candidate.State.ToDisplayString(), StringComparer.Ordinal)
        ];
    }

    static bool IsValidDecideMethod(IMethodSymbol method, INamedTypeSymbol decideResultType) =>
        method.IsStatic &&
        method.DeclaredAccessibility == Accessibility.Public &&
        !method.IsGenericMethod &&
        !method.ReturnsByRef &&
        !method.ReturnsByRefReadonly &&
        SymbolEqualityComparer.Default.Equals(method.ReturnType, decideResultType) &&
        method.Parameters.Length is 1 or 2 &&
        method.Parameters.All(static parameter => parameter.RefKind == RefKind.None && !parameter.IsParams);

    static bool SatisfiesICommandConstraint(
        ITypeSymbol commandType,
        ITypeSymbol stateType,
        INamedTypeSymbol commandInterfaceType)
    {
        if (stateType.TypeKind == TypeKind.Error)
        {
            return false;
        }

        if (commandType.TypeKind == TypeKind.Error)
        {
            return false;
        }

        if (commandType is ITypeParameterSymbol typeParameter)
        {
            return typeParameter.ConstraintTypes.Any(constraint =>
                SatisfiesICommandConstraint(constraint, stateType, commandInterfaceType));
        }

        if (commandType is not INamedTypeSymbol namedType)
        {
            return false;
        }

        if (TryGetStateFromICommand(namedType, commandInterfaceType, out var namedStateType) &&
            SymbolEqualityComparer.Default.Equals(namedStateType, stateType))
        {
            return true;
        }

        return namedType.AllInterfaces.Any(implementedInterface =>
            TryGetStateFromICommand(implementedInterface, commandInterfaceType, out var interfaceStateType) &&
            SymbolEqualityComparer.Default.Equals(interfaceStateType, stateType));
    }

    static void TryAddCandidate(
        ITypeSymbol commandType,
        ITypeSymbol stateType,
        List<(ITypeSymbol Command, ITypeSymbol State)> candidates)
    {
        if (candidates.Any(candidate =>
            SymbolEqualityComparer.Default.Equals(candidate.Command, commandType) &&
            SymbolEqualityComparer.Default.Equals(candidate.State, stateType)))
        {
            return;
        }

        candidates.Add((commandType, stateType));
    }

    static bool TryGetCommandState(
        ITypeSymbol commandType,
        INamedTypeSymbol commandInterfaceType,
        out ITypeSymbol stateType)
    {
        stateType = null!;

        if (commandType.TypeKind == TypeKind.Error)
        {
            return false;
        }

        if (commandType is ITypeParameterSymbol typeParameter)
        {
            foreach (var constraintType in typeParameter.ConstraintTypes)
            {
                if (TryGetCommandState(constraintType, commandInterfaceType, out stateType))
                {
                    return true;
                }
            }

            return false;
        }

        if (commandType is not INamedTypeSymbol namedType)
        {
            return false;
        }

        if (TryGetStateFromICommand(namedType, commandInterfaceType, out stateType))
        {
            return true;
        }

        foreach (var implementedInterface in namedType.AllInterfaces)
        {
            if (TryGetStateFromICommand(implementedInterface, commandInterfaceType, out stateType))
            {
                return true;
            }
        }

        return false;
    }

    static bool TryGetStateFromICommand(
        INamedTypeSymbol type,
        INamedTypeSymbol commandInterfaceType,
        out ITypeSymbol stateType)
    {
        if (SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, commandInterfaceType) &&
            type.TypeArguments.Length == 1 &&
            type.TypeArguments[0].TypeKind != TypeKind.Error)
        {
            stateType = type.TypeArguments[0];
            return true;
        }

        stateType = null!;
        return false;
    }

    static string GetAttributeName(SemanticModel semanticModel, TypeDeclarationSyntax declaration)
    {
        var attributeType = semanticModel.Compilation.GetTypeByMetadataName("Filin.DeciderAttribute");

        if (attributeType is null)
        {
            return "global::Filin.Decider";
        }

        var position = declaration.SpanStart;

        if (IsAttributeType(semanticModel, position, "DeciderAttribute", attributeType))
        {
            return "Decider";
        }

        if (IsAttributeType(semanticModel, position, "Filin.DeciderAttribute", attributeType))
        {
            return "Filin.Decider";
        }

        return "global::Filin.Decider";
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

    static string GetDeciderInterfaceName(
        SemanticModel semanticModel,
        int position,
        ITypeSymbol commandType,
        ITypeSymbol stateType)
    {
        var deciderType = semanticModel.Compilation.GetTypeByMetadataName("Filin.IDecider`2");
        var commandName = GetTypeName(semanticModel, position, commandType);
        var stateName = GetTypeName(semanticModel, position, stateType);

        if (deciderType is null)
        {
            return $"global::Filin.IDecider<{commandName}, {stateName}>";
        }

        var shortName = $"IDecider<{commandName}, {stateName}>";

        if (ResolvesToDecider(semanticModel, position, shortName, deciderType, commandType, stateType))
        {
            return shortName;
        }

        var qualifiedName = $"Filin.IDecider<{commandName}, {stateName}>";

        if (ResolvesToDecider(semanticModel, position, qualifiedName, deciderType, commandType, stateType))
        {
            return qualifiedName;
        }

        return $"global::Filin.IDecider<{commandName}, {stateName}>";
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

    static bool ResolvesToDecider(
        SemanticModel semanticModel,
        int position,
        string typeName,
        INamedTypeSymbol deciderType,
        ITypeSymbol commandType,
        ITypeSymbol stateType)
    {
        var resolvedType = semanticModel.GetSpeculativeTypeInfo(
            position,
            SyntaxFactory.ParseTypeName(typeName),
            SpeculativeBindingOption.BindAsTypeOrNamespace).Type as INamedTypeSymbol;

        return resolvedType is not null &&
            SymbolEqualityComparer.Default.Equals(resolvedType.OriginalDefinition, deciderType) &&
            resolvedType.TypeArguments.Length == 2 &&
            SymbolEqualityComparer.Default.Equals(resolvedType.TypeArguments[0], commandType) &&
            SymbolEqualityComparer.Default.Equals(resolvedType.TypeArguments[1], stateType);
    }
}
