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
/// Adds the <c>[Decider]</c> attribute to types reported by <c>FILIN002</c>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(DeciderAttributeCodeFixProvider)), Shared]
public sealed class DeciderAttributeCodeFixProvider : CodeFixProvider
{
    internal const string EquivalenceKey = "AddDeciderAttribute";

    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds => [DiagnosticDescriptors.MissingDeciderAttributeId];

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root?.FindNode(context.Span, getInnermostNodeForTie: true).FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } declaration)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                Localization.AddDeciderAttributeTitle,
                cancellationToken => AddDeciderAttributeAsync(context.Document, declaration, cancellationToken),
                EquivalenceKey),
            context.Diagnostics);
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
}
