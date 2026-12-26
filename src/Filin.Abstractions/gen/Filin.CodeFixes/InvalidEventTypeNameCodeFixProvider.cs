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

namespace Filin.CodeFixes;

/// <summary>
/// Provides code fixes for <c>FILIN302</c> diagnostics.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(InvalidEventTypeNameCodeFixProvider)), Shared]
public sealed class InvalidEventTypeNameCodeFixProvider : CodeFixProvider
{
    internal const string RemoveEventTypeAttributeEquivalenceKey = "RemoveEventTypeAttribute";
    internal const string MoveEventTypeVersionToArgumentEquivalenceKey = "MoveEventTypeVersionToArgument";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds =>
        [DiagnosticDescriptors.InvalidEventTypeNameId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => QueryEventTypesFixAllProvider.Instance;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root is null || context.Diagnostics.IsDefaultOrEmpty)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var targetExpression = QueryEventTypesCodeFixProvider.FindTargetExpression(root, context.Span);

        if (targetExpression is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            attribute.Parent is not AttributeListSyntax { Parent: TypeDeclarationSyntax })
        {
            return;
        }

        var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);

        if (semanticModel is null ||
            semanticModel.GetSymbolInfo(attribute, context.CancellationToken).Symbol is not IMethodSymbol constructor)
        {
            return;
        }

        var compilation = semanticModel.Compilation;
        var eventTypeAttribute = compilation.GetTypeByMetadataName(Constants.EventTypeAttribute);
        var queryEventTypesAttribute = compilation.GetTypeByMetadataName(Constants.QueryEventTypesAttribute);

        if (SymbolEqualityComparer.Default.Equals(constructor.ContainingType, queryEventTypesAttribute))
        {
            RegisterQueryEventTypesCodeFixes(
                context,
                semanticModel,
                compilation,
                eventTypeAttribute,
                targetExpression,
                constructor,
                diagnostic);

            return;
        }

        if (SymbolEqualityComparer.Default.Equals(constructor.ContainingType, eventTypeAttribute))
        {
            RegisterEventTypeDeclarationCodeFixes(
                context,
                semanticModel,
                targetExpression,
                constructor,
                diagnostic);
        }
    }

    static void RegisterQueryEventTypesCodeFixes(
        CodeFixContext context,
        SemanticModel semanticModel,
        Compilation compilation,
        INamedTypeSymbol? eventTypeAttribute,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveQueryEventTypeTitle,
                cancellationToken => RemoveQueryEventTypeAsync(
                    context.Document,
                    targetExpression,
                    constructor,
                    cancellationToken),
                QueryEventTypesCodeFixProvider.RemoveQueryEventTypeEquivalenceKey),
            diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue ||
            eventTypeAttribute is null)
        {
            return;
        }

        var replacement = EventTypeNameValidation.SanitizeEventTypeName(constantValue.Value as string);

        if (!EventTypeNameValidation.IsValidName(replacement))
        {
            return;
        }

        var catalog = EventTypeCatalog.Create(compilation, eventTypeAttribute);

        if (!catalog.Contains(replacement))
        {
            return;
        }

        RegisterReplacement(context, targetExpression, replacement, diagnostic);
    }

    static void RegisterEventTypeDeclarationCodeFixes(
        CodeFixContext context,
        SemanticModel semanticModel,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.RemoveEventTypeAttributeTitle,
                cancellationToken => RemoveAttributeAsync(context.Document, targetExpression, cancellationToken),
                RemoveEventTypeAttributeEquivalenceKey),
            diagnostic);

        var constantValue = semanticModel.GetConstantValue(targetExpression, context.CancellationToken);

        if (!constantValue.HasValue)
        {
            return;
        }

        var versionSpecified = EventTypeAttributeSyntax.HasVersionParameter(constructor);
        var sanitized = EventTypeNameValidation.SanitizeEventTypeName(constantValue.Value as string);

        if (!versionSpecified &&
            EventTypeNameValidation.TryParseVersionSuffix(sanitized, out var baseName, out _, out var version) &&
            EventTypeNameValidation.IsValidName(baseName))
        {
            RegisterMoveVersion(context, targetExpression, baseName, version, diagnostic);
        }

        if (EventTypeNameValidation.IsValidEventTypeName(sanitized, versionSpecified))
        {
            RegisterReplacement(context, targetExpression, sanitized, diagnostic);
        }
    }

    static void RegisterMoveVersion(
        CodeFixContext context,
        ExpressionSyntax targetExpression,
        string baseName,
        uint version,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.MoveEventTypeVersionToArgumentTitle,
                cancellationToken => MoveEventTypeVersionAsync(
                    context.Document,
                    targetExpression,
                    baseName,
                    version,
                    cancellationToken),
                MoveEventTypeVersionToArgumentEquivalenceKey),
            diagnostic);
    }

    static void RegisterReplacement(
        CodeFixContext context,
        ExpressionSyntax targetExpression,
        string replacement,
        Diagnostic diagnostic)
    {
        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.GetReplaceQueryEventTypeTitle(replacement),
                cancellationToken => QueryEventTypesCodeFixProvider.ReplaceEventTypeAsync(
                    context.Document,
                    targetExpression,
                    replacement,
                    cancellationToken),
                QueryEventTypesCodeFixProvider.ReplaceQueryEventTypeEquivalenceKeyPrefix + replacement),
            diagnostic);
    }

    internal static async Task<Document> RemoveQueryEventTypeAsync(
        Document document,
        ExpressionSyntax targetExpression,
        IMethodSymbol constructor,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            !QueryEventTypesCodeFixProvider.TryRemoveEventTypeFromRoot(root, targetExpression, constructor, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    internal static async Task<Document> RemoveAttributeAsync(
        Document document,
        ExpressionSyntax targetExpression,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute ||
            !QueryEventTypesCodeFixProvider.TryRemoveAttributeFromRoot(root, attribute, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    internal static async Task<Document> MoveEventTypeVersionAsync(
        Document document,
        ExpressionSyntax targetExpression,
        string baseName,
        uint version,
        CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root is null ||
            !TryMoveVersionToArgument(root, targetExpression, baseName, version, out var newRoot) ||
            newRoot is null)
        {
            return document;
        }

        return document.WithSyntaxRoot(newRoot);
    }

    internal static bool TryMoveVersionToArgument(
        SyntaxNode root,
        ExpressionSyntax targetExpression,
        string baseName,
        uint version,
        out SyntaxNode? newRoot)
    {
        newRoot = null;

        if (targetExpression.FirstAncestorOrSelf<AttributeSyntax>() is not { ArgumentList: { } argumentList } attribute)
        {
            return false;
        }

        AttributeArgumentSyntax? nameArgument = null;

        for (var index = 0; index < argumentList.Arguments.Count; index++)
        {
            var argument = argumentList.Arguments[index];

            if (argument.Expression == targetExpression)
            {
                nameArgument = argument;
                break;
            }
        }

        if (nameArgument is null)
        {
            return false;
        }

        var nameLiteral = SyntaxFactory
            .LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(baseName))
            .WithTriviaFrom(targetExpression)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var updatedNameArgument = nameArgument
            .WithExpression(nameLiteral)
            .WithAdditionalAnnotations(Formatter.Annotation);
        var versionLiteral = SyntaxFactory.ParseExpression(FormatVersionLiteral(version));
        AttributeArgumentSyntax versionArgument;

        if (nameArgument.NameColon is not null)
        {
            versionArgument = SyntaxFactory.AttributeArgument(
                nameEquals: null,
                nameColon: SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("version")),
                expression: versionLiteral);
        }
        else
        {
            versionArgument = SyntaxFactory.AttributeArgument(versionLiteral);
        }

        var updatedArguments = argumentList.Arguments
            .Replace(nameArgument, updatedNameArgument)
            .Add(versionArgument);
        var updatedAttribute = attribute
            .WithArgumentList(argumentList.WithArguments(updatedArguments))
            .WithAdditionalAnnotations(Formatter.Annotation);

        newRoot = root.ReplaceNode(attribute, updatedAttribute);

        return true;
    }

    static string FormatVersionLiteral(uint version)
    {
        var text = version.ToString(CultureInfo.InvariantCulture);

        return version > int.MaxValue ? text + "u" : text;
    }
}
