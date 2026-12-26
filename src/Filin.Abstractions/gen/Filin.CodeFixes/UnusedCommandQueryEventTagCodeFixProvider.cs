using System.Collections.Immutable;
using System.Composition;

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
/// Provides code fixes for <c>FILIN501</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UnusedCommandQueryEventTagCodeFixProvider)), Shared]
public sealed class UnusedCommandQueryEventTagCodeFixProvider : CodeFixProvider
{
    internal const string RemoveEventTagEquivalenceKey = "RemoveEventTag";
    internal const string ReplaceEventTagEquivalenceKeyPrefix = "ReplaceEventTag:";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.UnusedCommandQueryEventTagId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        if (context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];

        if (diagnostic.Properties.ContainsKey(CommandQueryEventTagAnalysis.TargetAssemblyNameProperty))
        {
            await RegisterCrossProjectCodeFixesAsync(context, diagnostic).ConfigureAwait(false);
            return;
        }

        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return;
        }

        var targetExpression = AttributeValueCodeFixHelper.FindTargetExpression(root, context.Span);

        if (targetExpression is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.EventTagAttribute) is not { } eventTagAttribute ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTagAttribute) ||
            !CommandQueryEventTagAnalysis.TryGetEventTagTarget(
                semanticModel,
                attribute,
                context.CancellationToken,
                out var targetType,
                out var isDynamic) ||
            targetType is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveEventTagTitle,
                cancellationToken => RemoveEventTagAsync(context.Document, attribute, cancellationToken),
                RemoveEventTagEquivalenceKey),
            diagnostic);

        if (!isDynamic)
        {
            return;
        }

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue ||
            constantValue.Value is not string rawTag ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.IProjectorMetadataName) is not { } projectorInterface ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.ICommandMetadataName) is not { } commandInterface ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.IQueryMetadataName) is not { } queryInterface ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute) is not { } queryTagParametersAttribute)
        {
            return;
        }

        var currentTag = rawTag.Trim();

        if (currentTag.Length == 0)
        {
            return;
        }

        var stateTypes = CommandQueryEventTagAnalysis.GetStateTypes(targetType, commandInterface, queryInterface);

        if (stateTypes.IsDefaultOrEmpty)
        {
            return;
        }

        var projectorIndex = ProjectorTagIndex.Create(
            semanticModel.Compilation,
            projectorInterface,
            queryTagParametersAttribute);

        foreach (var replacement in projectorIndex.GetReplacementTags(stateTypes, isDynamic: true, currentTag))
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    Localization.GetReplaceEventTagTitle(replacement),
                    cancellationToken => ReplaceEventTagAsync(
                        context.Document,
                        targetExpression,
                        replacement,
                        cancellationToken),
                    ReplaceEventTagEquivalenceKeyPrefix + replacement),
                diagnostic);
        }
    }

    static async Task RegisterCrossProjectCodeFixesAsync(CodeFixContext context, Diagnostic diagnostic)
    {
        var properties = diagnostic.Properties;

        if (!properties.TryGetValue(CommandQueryEventTagAnalysis.TargetAssemblyNameProperty, out var assemblyName) ||
            string.IsNullOrEmpty(assemblyName) ||
            !properties.TryGetValue(CommandQueryEventTagAnalysis.TargetTypeMetadataNameProperty, out var metadataName) ||
            string.IsNullOrEmpty(metadataName) ||
            !properties.TryGetValue(CommandQueryEventTagAnalysis.EventTagProperty, out var rawTag) ||
            string.IsNullOrEmpty(rawTag) ||
            !properties.TryGetValue(CommandQueryEventTagAnalysis.EventTagIsDynamicProperty, out var isDynamicText) ||
            !bool.TryParse(isDynamicText, out var isDynamic))
        {
            return;
        }

        var solution = context.Document.Project.Solution;
        var target = await FindCrossProjectTargetAsync(
            solution,
            assemblyName!,
            metadataName!,
            rawTag!,
            isDynamic,
            context.CancellationToken).ConfigureAwait(false);

        if (target is null)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveEventTagTitle,
                cancellationToken => RemoveCrossProjectEventTagAsync(
                    solution,
                    target.DocumentId,
                    target.ExpressionSpan,
                    cancellationToken),
                RemoveEventTagEquivalenceKey),
            diagnostic);

        if (!isDynamic)
        {
            return;
        }

        var projectorRoot = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (projectorRoot is null || semanticModel is null)
        {
            return;
        }

        var declaration = projectorRoot
            .FindToken(context.Span.Start)
            .Parent?
            .FirstAncestorOrSelf<TypeDeclarationSyntax>();

        if (declaration is null ||
            semanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol projectorType ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.IProjectorMetadataName) is not { } projectorInterface ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.QueryTagParametersAttribute) is not { } queryTagParametersAttribute)
        {
            return;
        }

        var stateTypes = CommandQueryEventTagAnalysis.GetProjectorStateTypes(projectorType, projectorInterface);

        if (stateTypes.IsDefaultOrEmpty)
        {
            return;
        }

        var projectorIndex = ProjectorTagIndex.Create(
            semanticModel.Compilation,
            projectorInterface,
            queryTagParametersAttribute);

        foreach (var replacement in projectorIndex.GetReplacementTags(stateTypes, isDynamic: true, rawTag!))
        {
            context.RegisterCodeFix(
                CodeAction.Create(
                    Localization.GetReplaceEventTagTitle(replacement),
                    cancellationToken => ReplaceCrossProjectEventTagAsync(
                        solution,
                        target.DocumentId,
                        target.ExpressionSpan,
                        replacement,
                        cancellationToken),
                    ReplaceEventTagEquivalenceKeyPrefix + replacement),
                diagnostic);
        }
    }

    static async Task<CrossProjectTarget?> FindCrossProjectTargetAsync(
        Solution solution,
        string assemblyName,
        string metadataName,
        string tag,
        bool isDynamic,
        CancellationToken cancellationToken)
    {
        foreach (var project in solution.Projects)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!string.Equals(project.AssemblyName, assemblyName, StringComparison.Ordinal))
            {
                continue;
            }

            var compilation = await project.GetCompilationAsync(cancellationToken).ConfigureAwait(false);

            if (compilation?.GetTypeByMetadataName(metadataName) is not { } targetType ||
                compilation.GetTypeByMetadataName(Constants.EventTagAttribute) is not { } eventTagAttribute)
            {
                continue;
            }

            foreach (var attribute in EnumerateEventTagAttributes(targetType))
            {
                if (!CommandQueryEventTagAnalysis.TryGetEventTagInfo(
                        attribute,
                        eventTagAttribute,
                        out var attributeTag,
                        out var attributeIsDynamic,
                        out _) ||
                    !string.Equals(attributeTag, tag, StringComparison.Ordinal) ||
                    attributeIsDynamic != isDynamic)
                {
                    continue;
                }

                var attributeSyntax = attribute.ApplicationSyntaxReference is { } syntaxReference
                    ? await syntaxReference.GetSyntaxAsync(cancellationToken).ConfigureAwait(false) as AttributeSyntax
                    : null;
                var expression = attributeSyntax is not null
                    ? CommandQueryEventTagAnalysis.GetAttributeValueExpression(attributeSyntax)
                    : null;
                var document = attributeSyntax?.SyntaxTree is { } tree
                    ? solution.GetDocument(tree)
                    : null;

                if (document is null || expression is null)
                {
                    continue;
                }

                return new CrossProjectTarget(document.Id, expression.Span);
            }
        }

        return null;
    }

    static IEnumerable<AttributeData> EnumerateEventTagAttributes(INamedTypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            yield return attribute;
        }

        foreach (var member in type.GetMembers())
        {
            if (member is IPropertySymbol property)
            {
                foreach (var attribute in property.GetAttributes())
                {
                    yield return attribute;
                }
            }
            else if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                foreach (var parameter in constructor.Parameters)
                {
                    foreach (var attribute in parameter.GetAttributes())
                    {
                        yield return attribute;
                    }
                }
            }
        }
    }

    static async Task<Solution> RemoveCrossProjectEventTagAsync(
        Solution solution,
        DocumentId documentId,
        TextSpan expressionSpan,
        CancellationToken cancellationToken)
    {
        var document = solution.GetDocument(documentId);

        if (document is null)
        {
            return solution;
        }

        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var targetExpression = root is not null
            ? AttributeValueCodeFixHelper.FindTargetExpression(root, expressionSpan)
            : null;
        var attribute = targetExpression?.FirstAncestorOrSelf<AttributeSyntax>();

        if (root is null ||
            attribute is null ||
            !TryRemoveAttributeFromRoot(root, attribute, out var newRoot) ||
            newRoot is null)
        {
            return solution;
        }

        return solution.WithDocumentSyntaxRoot(documentId, newRoot);
    }

    static async Task<Solution> ReplaceCrossProjectEventTagAsync(
        Solution solution,
        DocumentId documentId,
        TextSpan expressionSpan,
        string replacement,
        CancellationToken cancellationToken)
    {
        var document = solution.GetDocument(documentId);

        if (document is null)
        {
            return solution;
        }

        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var targetExpression = root is not null
            ? AttributeValueCodeFixHelper.FindTargetExpression(root, expressionSpan)
            : null;

        if (root is null || targetExpression is null)
        {
            return solution;
        }

        var literalExpression = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(replacement))
            .WithTriviaFrom(targetExpression)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var newRoot = root.ReplaceNode(targetExpression, literalExpression);

        return solution.WithDocumentSyntaxRoot(documentId, newRoot);
    }

    static async Task<Document> RemoveEventTagAsync(
        Document document,
        AttributeSyntax attribute,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null || !TryRemoveAttributeFromRoot(root, attribute, out var newRoot) || newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    static async Task<Document> ReplaceEventTagAsync(
        Document document,
        ExpressionSyntax targetExpression,
        string replacement,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null)
        {
            return document;
        }

        var literalExpression = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(replacement))
            .WithTriviaFrom(targetExpression)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var newRoot = root.ReplaceNode(targetExpression, literalExpression);

        return document.WithSyntaxRoot(newRoot);
    }

    internal static bool TryRemoveAttributeFromRoot(SyntaxNode root, AttributeSyntax attribute, out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (attribute.Parent is not AttributeListSyntax attributeList)
        {
            return false;
        }

        if (attributeList.Attributes.Count > 1)
        {
            var updatedList = attributeList
                .WithAttributes(attributeList.Attributes.Remove(attribute))
                .WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(attributeList, updatedList);

            return true;
        }

        if (attributeList.Parent is TypeDeclarationSyntax declaration)
        {
            var updatedDeclaration = declaration.WithAttributeLists(declaration.AttributeLists.Remove(attributeList));

            if (declaration.AttributeLists.Count > 0 && declaration.AttributeLists[0] == attributeList)
            {
                updatedDeclaration = updatedDeclaration.WithLeadingTrivia(attributeList.GetLeadingTrivia());
            }

            updatedDeclaration = updatedDeclaration.WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(declaration, updatedDeclaration);

            return true;
        }

        if (attributeList.Parent is PropertyDeclarationSyntax property)
        {
            var updatedProperty = property.WithAttributeLists(property.AttributeLists.Remove(attributeList));

            if (property.AttributeLists.Count > 0 && property.AttributeLists[0] == attributeList)
            {
                updatedProperty = updatedProperty.WithLeadingTrivia(attributeList.GetLeadingTrivia());
            }

            updatedProperty = updatedProperty.WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(property, updatedProperty);

            return true;
        }

        if (attributeList.Parent is ParameterSyntax parameter)
        {
            var updatedParameter = parameter.WithAttributeLists(parameter.AttributeLists.Remove(attributeList));

            if (parameter.AttributeLists.Count > 0 && parameter.AttributeLists[0] == attributeList)
            {
                updatedParameter = updatedParameter.WithLeadingTrivia(attributeList.GetLeadingTrivia());
            }

            updatedParameter = updatedParameter.WithAdditionalAnnotations(Formatter.Annotation);
            newRoot = root.ReplaceNode(parameter, updatedParameter);

            return true;
        }

        return false;
    }

    sealed record CrossProjectTarget(DocumentId DocumentId, TextSpan ExpressionSpan);
}
