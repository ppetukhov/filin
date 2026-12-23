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
    static class QueryEmitter
    {
        static readonly TypeSyntax ProjectionIdTypeSyntax = ParseTypeName(Constants.ProjectionIdTypeFullName);
        static readonly TypeSyntax TagsTypeSyntax = ParseTypeName(Constants.TagsFullName);
        static readonly TypeSyntax ImmutableArrayTagParameterTypeSyntax = ParseTypeName($"global::System.Collections.Immutable.ImmutableArray<({Constants.IdSpanTypeFullName}, {Constants.IdSpanTypeFullName}, global::System.Collections.Immutable.ImmutableArray<int>)>");

        static readonly SyntaxToken IsMatchTagParamToken = Identifier("IsMatchTagParam");
        static readonly SyntaxToken MapTagParamToken = Identifier("MapTagParam");
        static readonly SyntaxToken WriteTagParamToken = Identifier("WriteTagParam");
        static readonly SyntaxToken CreateQueryCoreToken = Identifier("CreateQueryCore");
        static readonly SyntaxToken CreateProjectionIdCoreToken = Identifier("CreateProjectionIdCore");
        static readonly SyntaxToken QueryFieldToken = Identifier("Query");
        static readonly SyntaxToken QueryPartsToken = Identifier("QueryParts");
        static readonly SyntaxToken QueryTagParamsToken = Identifier("QueryTagParams");

        static readonly MethodDeclarationSyntax GetQueryWithTagParamsMethod = CreateGetQueryMethod(Identifier(Constants.GetQueryMethod), hasTagParams: true);
        static readonly MethodDeclarationSyntax GetQueryMethod = CreateGetQueryMethod(Identifier(Constants.GetQueryMethod), hasTagParams: false);
        static readonly MethodDeclarationSyntax GetProjectionIdWithTagParamsMethod = CreateGetProjectionIdMethod(Identifier(Constants.ProjectorIdProperty), Identifier(Constants.GetProjectionIdMethod), hasTagParams: true);
        static readonly MethodDeclarationSyntax GetProjectionIdMethod = CreateGetProjectionIdMethod(Identifier(Constants.ProjectorIdProperty), Identifier(Constants.GetProjectionIdMethod), hasTagParams: false);

        static readonly ClassDeclarationSyntax QueriesGeneratedSyntax = ClassDeclaration(
            attributeLists: SingletonList(Emitter.GeneratedCodeAttributeSyntax),
            modifiers: TokenList(Token(SyntaxKind.FileKeyword), Token(SyntaxKind.StaticKeyword)),
            identifier: Emitter.QueriesGeneratedToken,
            typeParameterList: null,
            parameterList: null,
            baseList: null,
            constraintClauses: default,
            members: default);

        static readonly MethodDeclarationSyntax IsMatchTagParamMethodSyntax = IsMatchTagParamMethod();
        static readonly MethodDeclarationSyntax CreateQueryCoreMethodSyntax = CreateQueryCoreMethod();
        static readonly MethodDeclarationSyntax CreateProjectionIdCoreSyntax = CreateProjectionIdCore();

        // internal static readonly DcbQuery Query = new DcbQuery([new DcbQueryItem(["Created", "CourseBooked"], ["course:77"])]);
        static FieldDeclarationSyntax CreateQueryField(bool isPrivate, ImmutableArray<QueryItem> queryItems)
        {
            var expr = ObjectCreationExpression(Emitter.QueryTypeSyntax, ArgumentList().AddArguments(Argument(QueryItemsCollectionExpression(queryItems))), null);

            var modifiers = isPrivate
                ? TokenList(Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.ReadOnlyKeyword))
                : TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.ReadOnlyKeyword));

            return FieldDeclaration(
                    attributeLists: default,
                    modifiers: modifiers,
                    declaration: VariableDeclaration(
                        Emitter.QueryTypeSyntax,
                        SingletonSeparatedList(
                            VariableDeclarator(
                                    identifier: QueryFieldToken,
                                    argumentList: null,
                                    initializer: EqualsValueClause(expr)
                            )
                        )
                    )
                );
        }

        // internal? static readonly ImmutableArray<DcbQueryItem> QueryParts = [new DcbQueryItem(["Created", "CourseBooked"], ["course:77"])]);
        static FieldDeclarationSyntax CreateQueryItemsArrayField(bool isPrivate, ImmutableArray<QueryItem> queryItems)
        {
            var modifiers = isPrivate
                ? TokenList(Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.ReadOnlyKeyword))
                : TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.ReadOnlyKeyword));

            return FieldDeclaration(
                    attributeLists: default,
                    modifiers: modifiers,
                    declaration: VariableDeclaration(
                        Emitter.ImmutableArrayQueryItemTypeSyntax,
                        SingletonSeparatedList(
                            VariableDeclarator(
                                    identifier: QueryPartsToken,
                                    argumentList: null,
                                    initializer: EqualsValueClause(QueryItemsCollectionExpression(queryItems))
                            )
                        )
                    )
                );
        }

        // static readonly ImmutableArray<(Identity, ImmutableArray<int>)> QueryTagParams = [("course:", [0]), ("student:", [1])];
        static FieldDeclarationSyntax CreateQueryTagParamsField(bool isPrivate, ImmutableArray<TagParameter> tagParameters)
        {
            var modifiers = isPrivate
                ? TokenList(Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.ReadOnlyKeyword))
                : TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword), Token(SyntaxKind.ReadOnlyKeyword));

            return FieldDeclaration(
                    attributeLists: default,
                    modifiers: modifiers,
                    declaration: VariableDeclaration(
                        ImmutableArrayTagParameterTypeSyntax,
                        SingletonSeparatedList(
                            VariableDeclarator(
                                    identifier: QueryTagParamsToken,
                                    argumentList: null,
                                    initializer: EqualsValueClause(TagParameterCollectionExpression(tagParameters))
                            )
                        )
                    )
                );
        }

        static CollectionExpressionSyntax TagParameterCollectionExpression(ImmutableArray<TagParameter> tagParameters)
        {
            var queryItemCreation = new List<CollectionElementSyntax>(capacity: tagParameters.Length);

            foreach (var tagParameter in tagParameters)
            {
                var idxs = tagParameter.QueryItemIndex;
                var collectionElemetTagList = new List<CollectionElementSyntax>(capacity: idxs.Length);

                foreach (var idx in idxs)
                {
                    collectionElemetTagList.Add(ExpressionElement(LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(idx))));
                }

                var tags = CollectionExpression(SeparatedList(collectionElemetTagList));

                var targetPrefix = tagParameter.TagParam + Constants.TagSuffixSeparator;
                var sourcePrefix = (tagParameter.From ?? tagParameter.TagParam) + Constants.TagSuffixSeparator;

                var evts = TupleExpression(SeparatedList([
                    Argument(targetPrefix.GetLiteralExpression()),
                    Argument(sourcePrefix.GetLiteralExpression()),
                    Argument(tags)
                ]));

                queryItemCreation.Add(ExpressionElement(evts));
            }

            return CollectionExpression(SeparatedList(queryItemCreation));
        }

        // [new DcbQueryItem(["Created", "CourseBooked"], ["course:77"])]
        static CollectionExpressionSyntax QueryItemsCollectionExpression(ImmutableArray<QueryItem> queryItems)
        {
            var queryItemCreation = new List<ObjectCreationExpressionSyntax>(capacity: queryItems.Length);

            foreach (var queryItem in queryItems)
            {
                var collectionElemetEventTypeList = new List<CollectionElementSyntax>(capacity: queryItem.EventTypes.Length);

                foreach (var evt in queryItem.EventTypes)
                {
                    collectionElemetEventTypeList.Add(ExpressionElement(evt.GetLiteralExpression()));
                }

                var evts = CollectionExpression(SeparatedList(collectionElemetEventTypeList));

                var collectionElemetTagList = new List<CollectionElementSyntax>(capacity: queryItem.Tags.Length);

                foreach (var tag in queryItem.Tags)
                {
                    collectionElemetTagList.Add(ExpressionElement(tag.GetLiteralExpression()));
                }

                var tags = CollectionExpression(SeparatedList(collectionElemetTagList));

                queryItemCreation.Add(ObjectCreationExpression(Emitter.QueryItemTypeSyntax, ArgumentList().AddArguments(Argument(evts), Argument(tags)), null));
            }

            return CollectionExpression(SeparatedList(queryItemCreation.Select(ExpressionElement).Cast<CollectionElementSyntax>()));
        }

        // static bool IsMatchTagParam(Identity tagParam, Tag tag) => tag.AsSpan().StartsWith(tagParam.AsSpan())
        static MethodDeclarationSyntax IsMatchTagParamMethod() =>
            MethodDeclaration(
                attributeLists: SingletonList(Emitter.AggressiveInliningAttributeSyntax),
                modifiers: TokenList(Token(SyntaxKind.StaticKeyword)),
                returnType: ParseTypeName("bool"),
                explicitInterfaceSpecifier: null,
                identifier: IsMatchTagParamToken,
                typeParameterList: default,
                constraintClauses: default,
                parameterList: ParameterList(
                    SeparatedList([
                        Parameter(attributeLists: default, modifiers: default, ParseTypeName(Constants.IdSpanTypeFullName), Identifier("tagParam"), null),
                        Parameter(attributeLists: default, modifiers: default, ParseTypeName(Constants.TagTypeFullName), Identifier("tag"), null)]
                    )),
                body: null,
                expressionBody: ArrowExpressionClause(InvocationExpression(
                        InvocationExpression(IdentifierName(Identifier("tag")).Member("AsSpan")).Member("StartsWith"),
                            ArgumentList().AddArguments(Argument(
                                InvocationExpression(IdentifierName(Identifier("tagParam")).Member("AsSpan")))
                                ))),
                semicolonToken: Token(SyntaxKind.SemicolonToken));

        // static Tag MapTagParam(IdSpan targetTagParam, IdSpan sourceTagParam, Tag tag)
        static readonly MethodDeclarationSyntax MapTagParamMethodSyntax = (MethodDeclarationSyntax)ParseMemberDeclaration(
            $$"""
            static {{Constants.TagTypeFullName}} {{MapTagParamToken}}({{Constants.IdSpanTypeFullName}} targetTagParam, {{Constants.IdSpanTypeFullName}} sourceTagParam, {{Constants.TagTypeFullName}} tag)
            {
                if (targetTagParam == sourceTagParam)
                {
                    return tag;
                }

                return new {{Constants.TagTypeFullName}}(global::System.String.Concat(targetTagParam.AsSpan(), tag.AsSpan()[sourceTagParam.AsSpan().Length..]));
            }
            """)!;

        // static int WriteTagParam(Span<char> destination, IdSpan targetTagParam, IdSpan sourceTagParam, Tag tag)
        static readonly MethodDeclarationSyntax WriteTagParamMethodSyntax = (MethodDeclarationSyntax)ParseMemberDeclaration(
            $$"""
            static int {{WriteTagParamToken}}(global::System.Span<char> destination, {{Constants.IdSpanTypeFullName}} targetTagParam, {{Constants.IdSpanTypeFullName}} sourceTagParam, {{Constants.TagTypeFullName}} tag)
            {
                if (targetTagParam == sourceTagParam)
                {
                    var tagSpan = tag.AsSpan();
                    tagSpan.CopyTo(destination);
                    return tagSpan.Length;
                }

                var targetSpan = targetTagParam.AsSpan();
                targetSpan.CopyTo(destination);
                var suffix = tag.AsSpan()[sourceTagParam.AsSpan().Length..];
                suffix.CopyTo(destination[targetSpan.Length..]);
                return targetSpan.Length + suffix.Length;
            }
            """)!;

        // static DcbQuery CreateQueryCore(ImmutableArray<DcbQueryItem> queryParts, ImmutableArray<(Identity, Identity, ImmutableArray<int>)> queryTagParams, Tags tags)
        static MethodDeclarationSyntax CreateQueryCoreMethod()
        {
            #region Method Block
            var statements = Block(
                // var queryItems = queryParts.ToList();
                LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                    .AddDeclarationVariables(
                        VariableDeclarator(Identifier("queryItems"), null,
                            EqualsValueClause(InvocationExpression(IdentifierName(Identifier("queryParts")).Member("ToList"))))),

                // foreach (var tagParam in queryTagParams)
                ForEachStatement(IdentifierName("var"), Identifier("tagParam"), IdentifierName(Identifier("queryTagParams")),
                    Block(
                        // var tagFound = false;
                        LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                            .AddDeclarationVariables(
                                VariableDeclarator(Identifier("tagFound"), null,
                                    EqualsValueClause(IdentifierName("false")))),

                        // foreach (var tag in tags)
                        ForEachStatement(IdentifierName("var"), Identifier("tag"), IdentifierName(Identifier("tags")),
                            Block(
                                // if (IsMatchTagParam(tagParam.Item2, tag))
                                IfStatement(
                                        InvocationExpression(IdentifierName(IsMatchTagParamToken),
                                            ArgumentList()
                                                .AddArguments(
                                                    Argument(IdentifierName(Identifier("tagParam")).Member("Item2")),
                                                    Argument(IdentifierName(Identifier("tag")))
                                                )
                                        ),
                                        Block(
                                            // var mappedTag = MapTagParam(tagParam.Item1, tagParam.Item2, tag);
                                            LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                                                .AddDeclarationVariables(
                                                    VariableDeclarator(Identifier("mappedTag"), null,
                                                        EqualsValueClause(InvocationExpression(IdentifierName(MapTagParamToken),
                                                            ArgumentList().AddArguments(
                                                                Argument(IdentifierName(Identifier("tagParam")).Member("Item1")),
                                                                Argument(IdentifierName(Identifier("tagParam")).Member("Item2")),
                                                                Argument(IdentifierName(Identifier("tag")))
                                                            ))))),
                                            // foreach (var queryIdx in tagParam.Item3)
                                            ForEachStatement(IdentifierName("var"), Identifier("queryIdx"), IdentifierName(Identifier("tagParam")).Member("Item3"),
                                                Block(
                                                    // var (qEventTypes, qTags) = queryItems[queryIdx];
                                                    ExpressionStatement(
                                                        AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                                            DeclarationExpression(IdentifierName("var"),
                                                                ParenthesizedVariableDesignation()
                                                                    .AddVariables(
                                                                        SingleVariableDesignation(Identifier("qEventTypes")),
                                                                        SingleVariableDesignation(Identifier("qTags"))
                                                                    )
                                                                ),
                                                                ElementAccessExpression(
                                                                        IdentifierName(Identifier("queryItems")),
                                                                        BracketedArgumentList([Argument(IdentifierName(Identifier("queryIdx")))])
                                                                    )
                                                        )
                                                    ),

                                                    // queryItems[queryIdx] = new(qEventTypes, [.. qTags, tag]);
                                                    ExpressionStatement(
                                                        AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                                            ElementAccessExpression(
                                                                IdentifierName(Identifier("queryItems")),
                                                                BracketedArgumentList([Argument(IdentifierName(Identifier("queryIdx")))])
                                                            ),
                                                            ObjectCreationExpression(OmittedTypeArgument(),
                                                                ArgumentList()
                                                                    .AddArguments(
                                                                        Argument(
                                                                            IdentifierName(Identifier("qEventTypes"))
                                                                        ),
                                                                        Argument(
                                                                            CollectionExpression(
                                                                                [
                                                                                    SpreadElement(IdentifierName(Identifier("qTags"))),
                                                                                    ExpressionElement(IdentifierName("mappedTag"))
                                                                                ]
                                                                            )
                                                                        )
                                                                    ),
                                                                null
                                                            )
                                                        )
                                                    )
                                                )
                                            ),
                                            // tagFound = true;
                                            ExpressionStatement(AssignmentExpression(SyntaxKind.SimpleAssignmentExpression, IdentifierName("tagFound"), IdentifierName("true")))
                                        )
                                )
                            )
                        ),
                        // if (!tagFound)
                        IfStatement(
                            PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, IdentifierName("tagFound")),
                            Block(
                                // var ex = new ArgumentException($"Required tag started with {tagParam.Item1}", nameof(tags));
                                LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                                    .AddDeclarationVariables(
                                        VariableDeclarator(Identifier("ex"), null,
                                            EqualsValueClause(ObjectCreationExpression(ParseTypeName("global::System.ArgumentException"),
                                                ArgumentList()
                                                    .AddArguments(
                                                        Argument(
                                                            InterpolatedStringExpression(Token(SyntaxKind.InterpolatedStringStartToken))
                                                                .AddContents(
                                                                    InterpolatedStringText().WithTextToken(Token(
                                                                        TriviaList(),
                                                                        SyntaxKind.InterpolatedStringTextToken,
                                                                        "Required tag started with ",
                                                                        string.Empty,
                                                                        TriviaList())),
                                                                    Interpolation(IdentifierName(Identifier("tagParam")).Member("Item2"))
                                                                )
                                                        ),
                                                        Argument(
                                                            InvocationExpression(IdentifierName(Identifier("nameof")),
                                                                ArgumentList()
                                                                    .AddArguments(
                                                                        Argument(IdentifierName(Identifier("tags")))
                                                                    )
                                                            )
                                                        )
                                                    ), null)
                                            )
                                        )
                                    ),
                                // ex.Data["TagParameter"] = tagParam.Item1.ToString();
                                ExpressionStatement(
                                    AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                        ElementAccessExpression(
                                            IdentifierName(Identifier("ex")).Member("Data"),
                                            BracketedArgumentList([Argument("TagParameter".GetLiteralExpression())])
                                        ),
                                        InvocationExpression(
                                            IdentifierName(Identifier("tagParam")).Member("Item2").Member("ToString")
                                        )
                                    )
                                ),
                                // ex.Data["Tags"] = tags.ToString();
                                ExpressionStatement(
                                    AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                        ElementAccessExpression(
                                            IdentifierName(Identifier("ex")).Member("Data"),
                                            BracketedArgumentList([Argument("Tags".GetLiteralExpression())])
                                        ),
                                        InvocationExpression(
                                            IdentifierName(Identifier("tags")).Member("ToString")
                                        )
                                    )
                                ),
                                // throw ex;
                                ThrowStatement(IdentifierName(Identifier("ex")))
                            )
                        )
                    )
                ),

                // return new DcbQuery([.. queryItems]);
                ReturnStatement(ObjectCreationExpression(Emitter.QueryTypeSyntax, ArgumentList()
                    .AddArguments(
                        Argument(CollectionExpression([SpreadElement(Token(SyntaxKind.DotDotToken), IdentifierName(Identifier("queryItems")))]))
                    ), null)
                )
            );
            #endregion

            return MethodDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword)),
                returnType: Emitter.QueryTypeSyntax,
                explicitInterfaceSpecifier: null,
                identifier: CreateQueryCoreToken,
                typeParameterList: default,
                constraintClauses: default,
                parameterList: ParameterList(
                    SeparatedList([
                        Parameter(attributeLists: default, modifiers: default, Emitter.ImmutableArrayQueryItemTypeSyntax, Identifier("queryParts"), null),
                        Parameter(attributeLists: default, modifiers: default, ImmutableArrayTagParameterTypeSyntax, Identifier("queryTagParams"), null),
                        Parameter(attributeLists: default, modifiers: default, TagsTypeSyntax, Identifier("tags"), null)]
                    )),
                body: statements,
                expressionBody: null,
                semicolonToken: Token(SyntaxKind.None));
        }

        // static DcbQuery CreateProjectionIdCore(ImmutableArray<(Identity, ImmutableArray<int>)> queryTagParams, ImmutableHashSet<Tag> tags)
        static MethodDeclarationSyntax CreateProjectionIdCore()
        {
            #region Method Block
            var statements = Block(
                // var minimumLength = 1;
                LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                    .AddDeclarationVariables(
                        VariableDeclarator(Identifier("minimumLength"), null,
                            EqualsValueClause(LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(1))))),

                // foreach (var tagParam in queryTagParams) { ... }
                ParseStatement(
                    """
                    foreach (var tagParam in queryTagParams)
                    {
                        var targetLength = tagParam.Item1.AsSpan().Length;

                        foreach (var tag in tags)
                        {
                            minimumLength += tag.AsSpan().Length + targetLength + 1;
                        }
                    }
                    """),

                // var buf = global::System.Buffers.ArrayPool<char>.Shared.Rent(minimumLength);
                LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                    .AddDeclarationVariables(
                        VariableDeclarator(Identifier("buf"), null,
                            EqualsValueClause(InvocationExpression(ParseTypeName("global::System.Buffers.ArrayPool<char>").Member("Shared").Member("Rent"),
                                ArgumentList(SingletonSeparatedList(Argument(IdentifierName(Identifier("minimumLength"))))))))),

                // var writtenBytes = 0;
                LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                    .AddDeclarationVariables(
                        VariableDeclarator(Identifier("writtenBytes"), null,
                            EqualsValueClause(LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(0))))),

                // try {} finaly{}
                TryStatement(
                    block: Block(
                        // var span = new Span<char>(buf);
                        LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                            .AddDeclarationVariables(
                                VariableDeclarator(Identifier("span"), null,
                                    EqualsValueClause(ObjectCreationExpression(ParseTypeName("global::System.Span<char>"),
                                        ArgumentList(SingletonSeparatedList(Argument(IdentifierName(Identifier("buf"))))), null)))),

                        // foreach (var (tagParam, sourceTagParam, _) in queryTagParams)
                        ForEachVariableStatement(
                            DeclarationExpression(IdentifierName("var"),
                                ParenthesizedVariableDesignation()
                                    .AddVariables(
                                        SingleVariableDesignation("tagParam".ToIdentifier()),
                                        SingleVariableDesignation("sourceTagParam".ToIdentifier()),
                                        DiscardDesignation()
                                    )
                                ),
                            IdentifierName(Identifier("queryTagParams")),
                            Block(
                                // var tagFound = false;
                                LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                                    .AddDeclarationVariables(
                                        VariableDeclarator(Identifier("tagFound"), null,
                                            EqualsValueClause(IdentifierName("false")))),

                                // foreach (var tag in tags)
                                ForEachStatement(IdentifierName("var"), Identifier("tag"), IdentifierName(Identifier("tags")),
                                    Block(
                                        // if (IsMatchTagParam(sourceTagParam, tag))
                                        IfStatement(
                                                InvocationExpression(IdentifierName(IsMatchTagParamToken),
                                                    ArgumentList()
                                                        .AddArguments(
                                                            Argument(IdentifierName(Identifier("sourceTagParam"))),
                                                            Argument(IdentifierName(Identifier("tag")))
                                                        )
                                                ),
                                                Block(
                                                    // var written = WriteTagParam(span, tagParam.Item1, tagParam.Item2, tag);
                                                    LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                                                        .AddDeclarationVariables(
                                                            VariableDeclarator(Identifier("written"), null,
                                                                EqualsValueClause(InvocationExpression(IdentifierName(WriteTagParamToken),
                                                                    ArgumentList().AddArguments(
                                                                        Argument(IdentifierName(Identifier("span"))),
                                                                        Argument(IdentifierName(Identifier("tagParam"))),
                                                                        Argument(IdentifierName(Identifier("sourceTagParam"))),
                                                                        Argument(IdentifierName(Identifier("tag")))
                                                                    ))))),

                                                    // span[written] = '&';
                                                    ExpressionStatement(
                                                        AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                                            ElementAccessExpression(
                                                                IdentifierName(Identifier("span")),
                                                                BracketedArgumentList([Argument(IdentifierName("written"))])
                                                            ),
                                                            LiteralExpression(SyntaxKind.CharacterLiteralExpression, Literal('&'))
                                                        )
                                                    ),

                                                    // span = span[(written + 1)..];
                                                    ExpressionStatement(
                                                        AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                                            IdentifierName(Identifier("span")),
                                                            ElementAccessExpression(
                                                                IdentifierName(Identifier("span")),
                                                                BracketedArgumentList([Argument(
                                                                    RangeExpression(ParenthesizedExpression(
                                                                        BinaryExpression(SyntaxKind.AddExpression,
                                                                            IdentifierName("written"),
                                                                            LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(1)))),
                                                                        Token(SyntaxKind.DotDotToken),
                                                                        null))
                                                                ])
                                                            )
                                                        )
                                                    ),

                                                    // writtenBytes += written + 1;
                                                    ExpressionStatement(
                                                        AssignmentExpression(SyntaxKind.AddAssignmentExpression,
                                                            IdentifierName(Identifier("writtenBytes")),
                                                            BinaryExpression(SyntaxKind.AddExpression,
                                                                IdentifierName("written"),
                                                                LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(1)))
                                                        )
                                                    ),
                                                    // tagFound = true;
                                                    ExpressionStatement(AssignmentExpression(SyntaxKind.SimpleAssignmentExpression, IdentifierName("tagFound"), IdentifierName("true")))
                                                )
                                        )
                                    )
                                ),
                                // if (!tagFound)
                                IfStatement(
                                    PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, IdentifierName("tagFound")),
                                    Block(
                                        // var ex = new ArgumentException($"Required tag started with {tagParam.Item1}", nameof(tags));
                                        LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                                            .AddDeclarationVariables(
                                                VariableDeclarator(Identifier("ex"), null,
                                                    EqualsValueClause(ObjectCreationExpression(ParseTypeName("global::System.ArgumentException"),
                                                        ArgumentList()
                                                            .AddArguments(
                                                                Argument(
                                                                    InterpolatedStringExpression(Token(SyntaxKind.InterpolatedStringStartToken))
                                                                        .AddContents(
                                                                            InterpolatedStringText().WithTextToken(Token(
                                                                                TriviaList(),
                                                                                SyntaxKind.InterpolatedStringTextToken,
                                                                                "Required tag started with ",
                                                                                string.Empty,
                                                                                TriviaList())),
                                                                            Interpolation(IdentifierName(Identifier("sourceTagParam")))
                                                                        )
                                                                ),
                                                                Argument(
                                                                    InvocationExpression(IdentifierName(Identifier("nameof")),
                                                                        ArgumentList()
                                                                            .AddArguments(
                                                                                Argument(IdentifierName(Identifier("tags")))
                                                                            )
                                                                    )
                                                                )
                                                            ), null)
                                                    )
                                                )
                                            ),
                                        // ex.Data["TagParameter"] = tagParam.Item1.ToString();
                                        ExpressionStatement(
                                            AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                                ElementAccessExpression(
                                                    IdentifierName(Identifier("ex")).Member("Data"),
                                                    BracketedArgumentList([Argument("TagParameter".GetLiteralExpression())])
                                                ),
                                                InvocationExpression(
                                                    IdentifierName(Identifier("sourceTagParam")).Member("ToString")
                                                )
                                            )
                                        ),
                                        // ex.Data["Tags"] = tags.ToString();
                                        ExpressionStatement(
                                            AssignmentExpression(SyntaxKind.SimpleAssignmentExpression,
                                                ElementAccessExpression(
                                                    IdentifierName(Identifier("ex")).Member("Data"),
                                                    BracketedArgumentList([Argument("Tags".GetLiteralExpression())])
                                                ),
                                                InvocationExpression(
                                                    IdentifierName(Identifier("tags")).Member("ToString")
                                                )
                                            )
                                        ),
                                        // throw ex;
                                        ThrowStatement(IdentifierName(Identifier("ex")))
                                    )
                                )
                            )
                        ),

                        // writtenBytes -= 1;
                        ExpressionStatement(
                            AssignmentExpression(SyntaxKind.SubtractAssignmentExpression,
                                IdentifierName(Identifier("writtenBytes")),
                                LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(1))
                            )
                        ),

                        // var raw = new string(buf, 0, writtenBytes);
                        LocalDeclarationStatement(VariableDeclaration(IdentifierName("var")))
                            .AddDeclarationVariables(
                                VariableDeclarator(Identifier("raw"), null,
                                    EqualsValueClause(
                                        ObjectCreationExpression(
                                            ParseTypeName("string"),
                                            ArgumentList()
                                                .AddArguments(
                                                    Argument(IdentifierName(Identifier("buf"))),
                                                    Argument(LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(0))),
                                                    Argument(IdentifierName(Identifier("writtenBytes")))
                                            ),
                                            null
                                        )
                                    )
                                )
                            ),

                        // return new ProjectionId(projectorId, new Identity(raw));
                        ReturnStatement(ObjectCreationExpression(ProjectionIdTypeSyntax, ArgumentList()
                            .AddArguments(
                                Argument(IdentifierName(Identifier("projectorId"))),
                                Argument(ObjectCreationExpression(ParseTypeName(Constants.IdSpanTypeFullName),
                                    ArgumentList(SingletonSeparatedList(Argument(IdentifierName(Identifier("raw"))))), null))
                            ), null)
                        )
                    ),
                    catches: default,
                    @finally: FinallyClause(
                        Block(
                            ExpressionStatement(
                                InvocationExpression(ParseTypeName("global::System.Buffers.ArrayPool<char>").Member("Shared").Member("Return"),
                                    ArgumentList(SingletonSeparatedList(Argument(IdentifierName(Identifier("buf"))))))
                                )
                        )
                    ))
            );
            #endregion

            return MethodDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword)),
                returnType: ProjectionIdTypeSyntax,
                explicitInterfaceSpecifier: null,
                identifier: CreateProjectionIdCoreToken,
                typeParameterList: default,
                constraintClauses: default,
                parameterList: ParameterList(
                    SeparatedList([
                        Parameter(attributeLists: default, modifiers: default, Emitter.ProjectoIdTypeSyntax, Identifier("projectorId"), null),
                        Parameter(attributeLists: default, modifiers: default, ImmutableArrayTagParameterTypeSyntax, Identifier("queryTagParams"), null),
                        Parameter(attributeLists: default, modifiers: default, TagsTypeSyntax, Identifier("tags"), null)]
                    )),
                body: statements,
                expressionBody: null,
                semicolonToken: Token(SyntaxKind.None));
        }

        // static DcbQuery methodName(ImmutableHashSet<Tag> tags)
        static MethodDeclarationSyntax CreateGetQueryMethod(SyntaxToken methodName, bool hasTagParams) =>
            MethodDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.StaticKeyword)),
                returnType: Emitter.QueryTypeSyntax,
                explicitInterfaceSpecifier: null,
                identifier: methodName,
                typeParameterList: default,
                constraintClauses: default,
                parameterList: ParameterList(SingletonSeparatedList(Parameter(attributeLists: default, modifiers: default, TagsTypeSyntax, hasTagParams ? Identifier("tags") : Emitter.DiscardIdentifierToken, null))),
                body: null,
                expressionBody: hasTagParams
                    ? ArrowExpressionClause(
                        InvocationExpression(QualifiedName(IdentifierName(Emitter.QueriesGeneratedToken), IdentifierName(CreateQueryCoreToken)),
                            ArgumentList().AddArguments(
                                Argument(IdentifierName(QueryPartsToken)),
                                Argument(IdentifierName(QueryTagParamsToken)),
                                Argument(IdentifierName(Identifier("tags")))
                                )))
                    : ArrowExpressionClause(IdentifierName(QueryFieldToken)),
                semicolonToken: Token(SyntaxKind.SemicolonToken));

        // static ProjectionId methodName(ImmutableSortedSet<Tag> tags)
        static MethodDeclarationSyntax CreateGetProjectionIdMethod(SyntaxToken projectorIdIdentifier, SyntaxToken methodName, bool hasTagParams) =>
            MethodDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.StaticKeyword)),
                returnType: ProjectionIdTypeSyntax,
                explicitInterfaceSpecifier: null,
                identifier: methodName,
                typeParameterList: default,
                constraintClauses: default,
                parameterList: ParameterList(SingletonSeparatedList(Parameter(attributeLists: default, modifiers: default, TagsTypeSyntax, hasTagParams ? Identifier("tags") : Emitter.DiscardIdentifierToken, null))),
                body: null,
                expressionBody: hasTagParams
                    ? ArrowExpressionClause(
                        InvocationExpression(QualifiedName(IdentifierName(Emitter.QueriesGeneratedToken), IdentifierName(CreateProjectionIdCoreToken)),
                            ArgumentList().AddArguments(
                                Argument(IdentifierName(projectorIdIdentifier)),
                                Argument(IdentifierName(QueryTagParamsToken)),
                                Argument(IdentifierName(Identifier("tags")))
                                )))
                    : ArrowExpressionClause(ObjectCreationExpression(ProjectionIdTypeSyntax, ArgumentList()
                            .AddArguments(
                                Argument(IdentifierName(projectorIdIdentifier)),
                                Argument(DefaultExpression(ParseTypeName(Constants.IdSpanTypeFullName)))
                            ), null)),
                semicolonToken: Token(SyntaxKind.SemicolonToken));

        static IEnumerable<NamespaceDeclarationSyntax> GenerateClassHeirerarhy(SourceProductionContext ctx, ImmutableArray<Query> queries)
        {
            static IEnumerable<MemberDeclarationSyntax> MembersFactory((ObjectSpec TargetType, Query Item) tuple)
            {
                var (_, query) = tuple;

                var tagParameters = query is QueryParametrized qp ? qp.TagParameters : [];

                return tagParameters.IsDefaultOrEmpty
                    ? [CreateQueryField(isPrivate: true, queryItems: query.Items), GetQueryMethod, GetProjectionIdMethod]
                    : [
                        CreateQueryItemsArrayField(isPrivate: true, queryItems: query.Items),
                        CreateQueryTagParamsField(isPrivate: true, tagParameters: tagParameters),
                        GetQueryWithTagParamsMethod,
                        GetProjectionIdWithTagParamsMethod
                    ];
            }

            return Emitter.GenerateClassHeirerarhyCore(queries.Select(static x => (x.TargetType, x)), MembersFactory, ctx.CancellationToken);
        }

        internal static void EmitQueries(SourceProductionContext ctx, ImmutableArray<Query> queries)
        {
            if (queries is { IsDefaultOrEmpty: true })
            {
                return;
            }

            var eligibleQueries = queries
                .Where(query => PartialTypeHelper.IsPartialChain(query.TargetType.Type, ctx.CancellationToken))
                .ToImmutableArray();

            if (eligibleQueries is { IsDefaultOrEmpty: true })
            {
                return;
            }

            var cu = CompilationUnit()
                .AddUsings(
                    UsingDirective(ParseName("global::System")),
                    UsingDirective(ParseName("global::System.Collections.Immutable")),
                    UsingDirective(ParseName("global::System.Linq")))
                .AddMembers(QueriesGeneratedSyntax.AddMembers(IsMatchTagParamMethodSyntax, MapTagParamMethodSyntax, WriteTagParamMethodSyntax, CreateQueryCoreMethodSyntax, CreateProjectionIdCoreSyntax))
                .AddMembers([.. GenerateClassHeirerarhy(ctx, eligibleQueries)])
                .WithLeadingTrivia(Emitter.HeaderSyntaxTriviaList)
                .NormalizeWhitespace();

            ctx.CancellationToken.ThrowIfCancellationRequested();

            var sourceText = SourceText.From(cu.ToFullString(), Encoding.UTF8);

            ctx.AddSource("Queries.g.cs", sourceText);
        }
    }
}
