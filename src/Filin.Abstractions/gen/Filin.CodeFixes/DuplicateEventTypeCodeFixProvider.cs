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
/// Provides code fixes for <c>FILIN304</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DuplicateEventTypeCodeFixProvider)), Shared]
public sealed class DuplicateEventTypeCodeFixProvider : CodeFixProvider
{
    internal const string IncreaseEventTypeVersionEquivalenceKey = "IncreaseEventTypeVersion";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.DuplicateEventTypeId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => DuplicateEventTypeFixAllProvider.Instance;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var attribute = FindAttribute(root, context.Span);

        if (attribute is null)
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute) is not { } eventTypeAttribute ||
            !EventTypeAttributeSyntax.TryGetDeclaration(
                semanticModel,
                attribute,
                eventTypeAttribute,
                context.CancellationToken,
                out var declaration) ||
            !EventTypeNameValidation.IsValidEventTypeName(declaration.Name, declaration.VersionSpecified))
        {
            return;
        }

        var catalog = EventTypeDuplicateCatalog.Create(semanticModel.Compilation, eventTypeAttribute);

        if (!catalog.HasDuplicate(declaration.CanonicalName) ||
            catalog.FindNextVersion(declaration.Name, declaration.Version) is not { } nextVersion)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetIncreaseEventTypeVersionTitle(nextVersion),
                cancellationToken => IncreaseVersionAsync(context.Document, context.Span, nextVersion, cancellationToken),
                IncreaseEventTypeVersionEquivalenceKey),
            diagnostic);
    }

    internal static AttributeSyntax? FindAttribute(SyntaxNode root, TextSpan span)
    {
        var node = root.FindNode(span, getInnermostNodeForTie: true);

        if (node.FirstAncestorOrSelf<AttributeSyntax>() is { } attribute)
        {
            return attribute;
        }

        return root.FindToken(span.Start).Parent?.FirstAncestorOrSelf<AttributeSyntax>();
    }

    internal static bool TryApplyVersion(
        SyntaxNode root,
        AttributeSyntax attribute,
        IMethodSymbol constructor,
        uint version,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (UpdateAttribute(attribute, constructor, version) is not { } updatedAttribute)
        {
            return false;
        }

        newRoot = root.ReplaceNode(attribute, updatedAttribute);

        return true;
    }

    static async Task<Document> IncreaseVersionAsync(
        Document document,
        TextSpan span,
        uint version,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            semanticModel is null ||
            FindAttribute(root, span) is not { } attribute ||
            semanticModel.Compilation.GetTypeByMetadataName(Constants.EventTypeAttribute) is not { } eventTypeAttribute ||
            !EventTypeAttributeSyntax.TryGetDeclaration(
                semanticModel,
                attribute,
                eventTypeAttribute,
                cancellationToken,
                out var declaration) ||
            !TryApplyVersion(root, attribute, declaration.Constructor, version, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    static AttributeSyntax? UpdateAttribute(AttributeSyntax attribute, IMethodSymbol constructor, uint version)
    {
        if (attribute.ArgumentList is null)
        {
            return null;
        }

        var arguments = attribute.ArgumentList.Arguments;

        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            var parameter = QueryEventTypesSyntax.GetParameter(constructor, index, argument);

            if (parameter is null || parameter.Type.SpecialType != SpecialType.System_UInt32)
            {
                continue;
            }

            var literalExpression = SyntaxFactory
                .ParseExpression(version.ToString(CultureInfo.InvariantCulture))
                .WithTriviaFrom(argument.Expression);
            var updatedArgument = argument.WithExpression(literalExpression);
            var updatedArgumentList = attribute.ArgumentList.WithArguments(arguments.Replace(argument, updatedArgument));

            return attribute
                .WithArgumentList(updatedArgumentList)
                .WithAdditionalAnnotations(Formatter.Annotation);
        }

        var versionLiteral = SyntaxFactory.ParseExpression(version.ToString(CultureInfo.InvariantCulture));
        AttributeArgumentSyntax newArgument;

        if (arguments.Count > 0 && arguments[0].NameColon is not null)
        {
            newArgument = SyntaxFactory.AttributeArgument(
                nameEquals: null,
                nameColon: SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("version")),
                expression: versionLiteral);
        }
        else
        {
            newArgument = SyntaxFactory.AttributeArgument(versionLiteral);
        }

        return attribute
            .WithArgumentList(attribute.ArgumentList.WithArguments(arguments.Add(newArgument)))
            .WithAdditionalAnnotations(Formatter.Annotation);
    }
}
