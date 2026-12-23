using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

static class PartialTypeHelper
{
    internal static bool IsPartialChain(INamedTypeSymbol type, CancellationToken token)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
        {
            token.ThrowIfCancellationRequested();

            if (!IsPartial(current, token))
            {
                return false;
            }
        }

        return true;
    }

    internal static bool IsPartial(INamedTypeSymbol type, CancellationToken token)
    {
        foreach (var syntaxReference in type.DeclaringSyntaxReferences)
        {
            token.ThrowIfCancellationRequested();

            if (syntaxReference.GetSyntax(token) is TypeDeclarationSyntax declaration &&
                declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return true;
            }
        }

        return false;
    }
}
