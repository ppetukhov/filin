using System.Collections.Immutable;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Filin.Generators.Tests;

static class CodeFixTestHelper
{
    internal static (SyntaxTree Tree, SemanticModel Model) CreateSyntaxModel(string source)
    {
        var compilation = GeneratorHarness.CreateCompilation(source);
        var tree = compilation.SyntaxTrees.Last();

        return (tree, compilation.GetSemanticModel(tree));
    }

    internal static AttributeSyntax FindAttribute(SyntaxTree tree, string name, int index = 0) =>
        TryFindAttribute(tree, name, index)
        ?? throw new InvalidOperationException($"Attribute '{name}' was not found.");

    internal static AttributeSyntax? TryFindAttribute(SyntaxTree tree, string name, int index = 0)
    {
        var attributes = tree.GetRoot()
            .DescendantNodes()
            .OfType<AttributeSyntax>()
            .Where(attribute => string.Equals(GetAttributeName(attribute), name, StringComparison.Ordinal))
            .ToArray();

        return index < attributes.Length ? attributes[index] : null;
    }

    internal static IMethodSymbol GetAttributeConstructor(SemanticModel model, AttributeSyntax attribute) =>
        model.GetSymbolInfo(attribute, TestContext.Current.CancellationToken).Symbol as IMethodSymbol
        ?? throw new InvalidOperationException("Attribute constructor was not resolved.");

    internal static async Task<Diagnostic> CreateDiagnosticAsync(
        Document document,
        string diagnosticId,
        TextSpan span,
        ImmutableDictionary<string, string?>? properties = null)
    {
        var tree = await document.GetSyntaxTreeAsync(TestContext.Current.CancellationToken)
            ?? throw new InvalidOperationException("Syntax tree was not created.");
        var descriptor = new DiagnosticDescriptor(
            diagnosticId,
            "Test diagnostic",
            "Test diagnostic",
            "Test",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        return Diagnostic.Create(descriptor, Location.Create(tree, span), properties: properties);
    }

    static string GetAttributeName(AttributeSyntax attribute)
    {
        var name = attribute.Name.ToString();

        if (name.EndsWith("Attribute", StringComparison.Ordinal))
        {
            name = name.Substring(0, name.Length - "Attribute".Length);
        }

        var separatorIndex = name.LastIndexOf('.');

        return separatorIndex >= 0 ? name.Substring(separatorIndex + 1) : name;
    }
}
