using System.Collections.Immutable;

using Filin.Generators.Specs;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Filin.Generators;

partial class CodeGenerator
{
    sealed record TagTarget(
        ObjectSpec TargetType,
        bool ImplementsIWithQueryTags,
        bool IsPartial,
        bool HasOwnGetTagsMethod,
        bool HasInheritedGetTagsMethod,
        bool ShouldGenerateGetTags,
        bool ShouldReportMissingPartial)
    {
        public bool HasUserGetTagsMethod => HasOwnGetTagsMethod || HasInheritedGetTagsMethod;
    }

    static class TagTargetsParser
    {
        const string IWithQueryTagsMetadataName = "Filin.IWithQueryTags";

        internal static IncrementalValueProvider<ImmutableArray<TagTarget>> ParseTagTargets(SyntaxValueProvider syntaxValueProvider)
            => syntaxValueProvider.CreateSyntaxProvider(
                    predicate: static (node, ct) =>
                    {
                        ct.ThrowIfCancellationRequested();

#pragma warning disable IDE0072 // Add missing cases
                        return node.Kind() switch
                        {
                            SyntaxKind.RecordDeclaration or SyntaxKind.RecordStructDeclaration or SyntaxKind.ClassDeclaration or SyntaxKind.StructDeclaration => true,
                            _ => false
                        };
#pragma warning restore IDE0072 // Add missing cases
                    },
                    transform: static (ctx, ct) => Convert(ctx, ct))
                .Where(static x => x is not null)
                .Select(static (x, _) => x!)
                .Collect()
                .Select(static (targets, ct) => Normalize(targets, ct))
                .WithTrackingName($"select_{nameof(TagTarget)}");

        static TagTarget? Convert(GeneratorSyntaxContext ctx, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            if (ctx.SemanticModel.GetDeclaredSymbol((TypeDeclarationSyntax)ctx.Node, token) is not INamedTypeSymbol type)
            {
                return null;
            }

            if (type.TypeKind is TypeKind.Interface or TypeKind.Delegate or TypeKind.Enum or not (TypeKind.Class or TypeKind.Struct))
            {
                return null;
            }

            if (IsGeneric(type))
            {
                return null;
            }

            var implementsIWithQueryTags = ImplementsIWithQueryTags(type, ctx.SemanticModel.Compilation);
            var hasOwnGetTagsMethod = HasOwnGetTagsMethod(type);

            if (!implementsIWithQueryTags && !hasOwnGetTagsMethod)
            {
                return null;
            }

            return new TagTarget(
                TargetType: new ObjectSpec(type),
                ImplementsIWithQueryTags: implementsIWithQueryTags,
                IsPartial: IsPartial(type, token),
                HasOwnGetTagsMethod: hasOwnGetTagsMethod,
                HasInheritedGetTagsMethod: implementsIWithQueryTags && HasInheritedGetTagsMethod(type),
                ShouldGenerateGetTags: false,
                ShouldReportMissingPartial: false);
        }

        static bool IsGeneric(INamedTypeSymbol type)
        {
            for (INamedTypeSymbol? current = type; current is not null; current = current.ContainingType)
            {
                if (current.TypeParameters.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        static bool ImplementsIWithQueryTags(INamedTypeSymbol type, Compilation compilation)
        {
            var interfaceSymbol = compilation.GetTypeByMetadataName(IWithQueryTagsMetadataName);

            if (interfaceSymbol is null)
            {
                return false;
            }

            if (SymbolEqualityComparer.Default.Equals(type, interfaceSymbol))
            {
                return true;
            }

            foreach (var implementedInterface in type.AllInterfaces)
            {
                if (SymbolEqualityComparer.Default.Equals(implementedInterface, interfaceSymbol))
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasOwnGetTagsMethod(INamedTypeSymbol type)
        {
            foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
            {
                if (IsGetTagsMethod(method, inherited: false))
                {
                    return true;
                }
            }

            return false;
        }

        static bool HasInheritedGetTagsMethod(INamedTypeSymbol type)
        {
            for (var baseType = type.BaseType; baseType is not null; baseType = baseType.BaseType)
            {
                foreach (var method in baseType.GetMembers().OfType<IMethodSymbol>())
                {
                    if (IsGetTagsMethod(method, inherited: true))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        static bool IsGetTagsMethod(IMethodSymbol method, bool inherited)
        {
            if (method.Parameters.Length != 0)
            {
                return false;
            }

            if (inherited)
            {
                if (method.IsStatic || method.IsAbstract)
                {
                    return false;
                }

                if (method.MethodKind is not MethodKind.ExplicitInterfaceImplementation && method.DeclaredAccessibility is Accessibility.Private)
                {
                    return false;
                }
            }

            if (string.Equals(method.Name, Constants.GetTagsMethod, StringComparison.Ordinal))
            {
                return true;
            }

            foreach (var explicitImplementation in method.ExplicitInterfaceImplementations)
            {
                if (string.Equals(explicitImplementation.Name, Constants.GetTagsMethod, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        static bool IsPartial(INamedTypeSymbol type, CancellationToken token)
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

        static ImmutableArray<TagTarget> Normalize(ImmutableArray<TagTarget> targets, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            var unique = new Dictionary<string, TagTarget>(StringComparer.Ordinal);

            foreach (var target in targets)
            {
                token.ThrowIfCancellationRequested();

                var key = target.TargetType.IdentifierCompatibleSubstring;

                if (unique.TryGetValue(key, out var existing))
                {
                    unique[key] = existing with
                    {
                        ImplementsIWithQueryTags = existing.ImplementsIWithQueryTags || target.ImplementsIWithQueryTags,
                        IsPartial = existing.IsPartial || target.IsPartial,
                        HasOwnGetTagsMethod = existing.HasOwnGetTagsMethod || target.HasOwnGetTagsMethod,
                        HasInheritedGetTagsMethod = existing.HasInheritedGetTagsMethod || target.HasInheritedGetTagsMethod,
                    };
                }
                else
                {
                    unique.Add(key, target);
                }
            }

            token.ThrowIfCancellationRequested();

            var generatedCache = new Dictionary<string, bool>(StringComparer.Ordinal);

            bool HasGeneratingBase(TagTarget target)
            {
                for (var baseType = target.TargetType.Type.BaseType; baseType is not null; baseType = baseType.BaseType)
                {
                    token.ThrowIfCancellationRequested();

                    var baseKey = new ObjectSpec(baseType).IdentifierCompatibleSubstring;

                    if (unique.TryGetValue(baseKey, out var baseTarget) && WillGenerate(baseTarget))
                    {
                        return true;
                    }
                }

                return false;
            }

            bool WillGenerate(TagTarget target)
            {
                var key = target.TargetType.IdentifierCompatibleSubstring;

                if (generatedCache.TryGetValue(key, out var cached))
                {
                    return cached;
                }

                generatedCache[key] = false;

                var result = target.ImplementsIWithQueryTags &&
                    target.IsPartial &&
                    !target.HasOwnGetTagsMethod &&
                    !target.HasInheritedGetTagsMethod &&
                    !HasGeneratingBase(target);

                generatedCache[key] = result;

                return result;
            }

            var result = ImmutableArray.CreateBuilder<TagTarget>(unique.Count);

            foreach (var target in unique.Values.OrderBy(static x => x.TargetType.IdentifierCompatibleSubstring, StringComparer.Ordinal))
            {
                token.ThrowIfCancellationRequested();

                var hasGeneratingBase = target.ImplementsIWithQueryTags && HasGeneratingBase(target);

                var updated = target with
                {
                    ShouldGenerateGetTags = WillGenerate(target),
                    ShouldReportMissingPartial = target.ImplementsIWithQueryTags &&
                        !target.IsPartial &&
                        !target.HasOwnGetTagsMethod &&
                        !target.HasInheritedGetTagsMethod &&
                        !hasGeneratingBase,
                };

                result.Add(updated);
            }

            return result.ToImmutable();
        }
    }
}
