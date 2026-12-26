using System.Collections.Immutable;
using System.Text;

using Filin.Generators.Extensions;
using Filin.Generators.Specs;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace Filin.Generators;

partial class CodeGenerator
{
    sealed partial class ProjectorIdEmitter(TypeDefinitions typeDefinitions, GenerationOptions options)
    {
        static readonly SyntaxToken ProjectorIdIdentifierToken = Identifier(Constants.ProjectorIdProperty);
        static readonly SyntaxToken InMemoryOnlyIdentifierToken = Identifier(Constants.InMemoryOnlyProperty);

        readonly TypeManifestProviderEmitter _metadataEmitter = new(typeDefinitions);
        readonly string _namespaceMetadata = Emitter.GetConfigurationNamespace(options);

        internal void EmitProjectIds(SourceProductionContext context, ImmutableArray<ProjectorId> projectorIds)
        {
            if (projectorIds is { IsDefaultOrEmpty: true })
            {
                return;
            }

            var eligibleProjectorIds = projectorIds
                .Where(x =>
                    x.TargetType.Type.Interfaces.Any(typeDefinitions.IsProjector) &&
                    PartialTypeHelper.IsPartialChain(x.TargetType.Type, context.CancellationToken))
                .ToImmutableArray();

            if (eligibleProjectorIds is { IsDefaultOrEmpty: true })
            {
                return;
            }

            var props = GenerateClassHeirerarhy(context, eligibleProjectorIds.Select(static x => (x.TargetType, x))).ToList();

            context.CancellationToken.ThrowIfCancellationRequested();

            if (props is { Count: > 0 })
            {
                var metadataClass = _metadataEmitter.CreateTypeManifestProvider(eligibleProjectorIds);
                var metadataAttribute = AttributeList()
                    .WithTarget(AttributeTargetSpecifier(Token(SyntaxKind.AssemblyKeyword)))
                    .WithAttributes(
                        SingletonSeparatedList(
                            Attribute(ParseName(Constants.TypeManifestProviderAttribute))
                                .AddArgumentListArguments(AttributeArgument(TypeOfExpression(QualifiedName(IdentifierName(_namespaceMetadata), IdentifierName(metadataClass.Identifier.Text)))))
                    ));

                var cu = CompilationUnit()
                    .WithAttributeLists(SingletonList(metadataAttribute))
                    .AddMembers([.. props])
                    .AddMembers(NamespaceDeclaration(ParseName(_namespaceMetadata)).AddMembers(metadataClass))
                    .WithLeadingTrivia(Emitter.HeaderSyntaxTriviaList)
                    .NormalizeWhitespace();

                var sourceText = SourceText.From(cu.ToFullString(), Encoding.UTF8);

                context.AddSource("Projectors.g.cs", sourceText);
            }
        }

        static IEnumerable<NamespaceDeclarationSyntax> GenerateClassHeirerarhy(SourceProductionContext ctx, IEnumerable<(ObjectSpec TargetType, ProjectorId ProjectorId)> tuples)
        {
            static IEnumerable<MemberDeclarationSyntax> MembersFactory((ObjectSpec TargetType, ProjectorId ProjectorId) tuple)
            {
                return [
                    PropertyDeclaration(
                        attributeLists: default,
                        modifiers: TokenList(Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.PublicKeyword)),
                        type: Emitter.ProjectoIdTypeSyntax,
                        explicitInterfaceSpecifier: null,
                        identifier: ProjectorIdIdentifierToken,
                        accessorList: AccessorList(SingletonList(AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(Token(SyntaxKind.SemicolonToken)))),
                        expressionBody: null,
                        initializer: EqualsValueClause(tuple.ProjectorId.Id.GetLiteralExpression()),
                        semicolonToken: Token(SyntaxKind.SemicolonToken)),
                    PropertyDeclaration(
                        attributeLists: default,
                        modifiers: TokenList(Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.PublicKeyword)),
                        type: PredefinedType(Token(SyntaxKind.BoolKeyword)),
                        explicitInterfaceSpecifier: null,
                        identifier: InMemoryOnlyIdentifierToken,
                        accessorList: AccessorList(SingletonList(AccessorDeclaration(SyntaxKind.GetAccessorDeclaration).WithSemicolonToken(Token(SyntaxKind.SemicolonToken)))),
                        expressionBody: null,
                        initializer: EqualsValueClause(LiteralExpression(tuple.ProjectorId.InMemoryOnly ? SyntaxKind.TrueLiteralExpression : SyntaxKind.FalseLiteralExpression)),
                        semicolonToken: Token(SyntaxKind.SemicolonToken))
                ];
            }

            return Emitter.GenerateClassHeirerarhyCore(tuples.Select(static x => (x.TargetType, x.ProjectorId)), MembersFactory, ctx.CancellationToken);
        }
    }
}
