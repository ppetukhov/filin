using System.Collections.Immutable;
using System.Composition;
using System.Globalization;

using Filin.Generators;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Text;

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN012</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MissingQueryEventTypesCodeFixProvider)), Shared]
public sealed class MissingQueryEventTypesCodeFixProvider : CodeFixProvider
{
    internal const string AddQueryEventTypesEquivalenceKey = "AddQueryEventTypes";
    internal const string ChangeQueryIdEquivalenceKeyPrefix = "ChangeQueryId:";
    internal const string RemoveQueryAttributeEquivalenceKey = "RemoveQueryAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.MissingQueryEventTypesId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => MissingQueryEventTypesFixAllProvider.Instance;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var attribute = FindTargetAttribute(root, context.Span);

        if (attribute is null ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax declaration })
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            !TryGetQueryAttributeConstructor(semanticModel, attribute, context.CancellationToken, out var constructor) ||
            semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol targetType ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute) is not { } queryEventTypesAttribute ||
            !QueryAttributeSyntax.TryGetQueryId(
                attribute,
                constructor,
                semanticModel,
                context.CancellationToken,
                out var queryId))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetAddQueryEventTypesTitle(queryId),
                cancellationToken => AddQueryEventTypesAsync(
                    context.Document,
                    attribute,
                    queryId,
                    cancellationToken),
                AddQueryEventTypesEquivalenceKey),
            diagnostic);

        foreach (var candidate in QueryEventTypeSelection.GetQueryIds(targetType, queryEventTypesAttribute))
        {
            if (candidate == queryId)
            {
                continue;
            }

            var replacement = candidate;

            context.RegisterCodeFix(
                CodeAction.Create(
                    Localization.GetChangeQueryIdTitle(replacement),
                    cancellationToken => ChangeQueryIdAsync(
                        context.Document,
                        attribute,
                        constructor,
                        replacement,
                        cancellationToken),
                    ChangeQueryIdEquivalenceKeyPrefix + replacement.ToString(CultureInfo.InvariantCulture)),
                diagnostic);
        }

        var attributeName = GetQueryAttributeName(constructor.ContainingType);

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetRemoveQueryAttributeTitle(attributeName),
                cancellationToken => RemoveAttributeAsync(
                    context.Document,
                    attribute,
                    cancellationToken),
                RemoveQueryAttributeEquivalenceKey),
            diagnostic);
    }

    internal static AttributeSyntax? FindTargetAttribute(SyntaxNode root, TextSpan span)
    {
        var node = root.FindNode(span, getInnermostNodeForTie: true);

        if (node is AttributeSyntax attribute)
        {
            return attribute;
        }

        var token = root.FindToken(span.Start);

        return token.Parent?.FirstAncestorOrSelf<AttributeSyntax>();
    }

    internal static bool TryGetQueryAttributeConstructor(
        SemanticModel semanticModel,
        AttributeSyntax attribute,
        CancellationToken cancellationToken,
        out IMethodSymbol constructor)
    {
        constructor = null!;

        var queryTagsAttribute = semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryTagsAttribute);
        var queryTagParametersAttribute = semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute);

        if (queryTagsAttribute is null ||
            queryTagParametersAttribute is null ||
            semanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol symbol)
        {
            return false;
        }

        if (!SymbolEqualityComparer.Default.Equals(symbol.ContainingType, queryTagsAttribute) &&
            !SymbolEqualityComparer.Default.Equals(symbol.ContainingType, queryTagParametersAttribute))
        {
            return false;
        }

        constructor = symbol;

        return true;
    }

    internal static string GetQueryAttributeName(INamedTypeSymbol attributeClass) =>
        attributeClass.Name.EndsWith("Attribute", StringComparison.Ordinal)
            ? attributeClass.Name.Substring(0, attributeClass.Name.Length - "Attribute".Length)
            : attributeClass.Name;

    internal static string GetQueryEventTypesAttributeName(SemanticModel semanticModel, int position)
    {
        var attributeType = semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);

        if (attributeType is null)
        {
            return "global::Filin.QueryEventTypes";
        }

        if (IsAttributeType(semanticModel, position, "QueryEventTypesAttribute", attributeType))
        {
            return "QueryEventTypes";
        }

        if (IsAttributeType(semanticModel, position, "Filin.QueryEventTypesAttribute", attributeType))
        {
            return "Filin.QueryEventTypes";
        }

        return "global::Filin.QueryEventTypes";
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

    internal static SyntaxNode? AddQueryEventTypes(
        SyntaxNode root,
        AttributeSyntax attribute,
        int queryId,
        string attributeName)
    {
        if (attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax declaration })
        {
            return null;
        }

        var literal = SyntaxFactory.LiteralExpression(
            SyntaxKind.NumericLiteralExpression,
            SyntaxFactory.Literal(queryId));
        var queryEventTypesAttribute = SyntaxFactory.Attribute(
            SyntaxFactory.ParseName(attributeName),
            SyntaxFactory.AttributeArgumentList(
                SyntaxFactory.SingletonSeparatedList(SyntaxFactory.AttributeArgument(literal))));
        var attributeList = SyntaxFactory.AttributeList(
                SyntaxFactory.SingletonSeparatedList(queryEventTypesAttribute))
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

        return root.ReplaceNode(declaration, updatedDeclaration);
    }

    internal static SyntaxNode? ChangeQueryId(
        SyntaxNode root,
        AttributeSyntax attribute,
        int? queryIdArgumentIndex,
        int queryId)
    {
        var literal = SyntaxFactory.LiteralExpression(
            SyntaxKind.NumericLiteralExpression,
            SyntaxFactory.Literal(queryId));
        AttributeSyntax updatedAttribute;

        if (queryIdArgumentIndex is { } index &&
            attribute.ArgumentList is { } argumentList &&
            index >= 0 &&
            index < argumentList.Arguments.Count)
        {
            var argument = argumentList.Arguments[index];
            var updatedArgument = argument.WithExpression(literal.WithTriviaFrom(argument.Expression));
            updatedAttribute = attribute
                .WithArgumentList(argumentList.WithArguments(argumentList.Arguments.Replace(argument, updatedArgument)))
                .WithAdditionalAnnotations(Formatter.Annotation);
        }
        else
        {
            var updatedArgumentList = attribute.ArgumentList ?? SyntaxFactory.AttributeArgumentList();
            var queryIdArgument = SyntaxFactory.AttributeArgument(literal)
                .WithTrailingTrivia(SyntaxFactory.Space);
            updatedAttribute = attribute
                .WithArgumentList(updatedArgumentList.WithArguments(updatedArgumentList.Arguments.Insert(0, queryIdArgument)))
                .WithAdditionalAnnotations(Formatter.Annotation);
        }

        return root.ReplaceNode(attribute, updatedAttribute);
    }

    static async Task<Document> AddQueryEventTypesAsync(
        Document document,
        AttributeSyntax attribute,
        int queryId,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            semanticModel is null ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax declaration })
        {
            return document;
        }

        var attributeName = GetQueryEventTypesAttributeName(semanticModel, declaration.SpanStart);
        var newRoot = AddQueryEventTypes(root, attribute, queryId, attributeName);

        return newRoot is null ? document : document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> ChangeQueryIdAsync(
        Document document,
        AttributeSyntax attribute,
        IMethodSymbol constructor,
        int queryId,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            semanticModel is null ||
            !QueryAttributeSyntax.TryGetQueryIdArgument(
                attribute,
                constructor,
                semanticModel,
                cancellationToken,
                out var queryIdArgument,
                out _))
        {
            return document;
        }

        int? argumentIndex = queryIdArgument is null || attribute.ArgumentList is null
            ? null
            : attribute.ArgumentList.Arguments.IndexOf(queryIdArgument);
        var newRoot = ChangeQueryId(root, attribute, argumentIndex, queryId);

        return newRoot is null ? document : document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> RemoveAttributeAsync(
        Document document,
        AttributeSyntax attribute,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            !QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }
}
