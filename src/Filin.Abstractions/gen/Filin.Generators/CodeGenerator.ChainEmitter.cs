using System.Collections.Immutable;
using System.Globalization;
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
    sealed class ChainEmitter
    {
        const string ChainsGeneratedTypeName = "ChainsGenerated";

        static readonly SyntaxTokenList PublicStaticModifiers = TokenList(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.StaticKeyword));
        static readonly SyntaxTokenList InternalStaticModifiers = TokenList(Token(SyntaxKind.InternalKeyword), Token(SyntaxKind.StaticKeyword));
        static readonly SyntaxTokenList PrivateStaticModifiers = TokenList(Token(SyntaxKind.StaticKeyword));
        static readonly SyntaxTokenList ConstPublicModifiers = TokenList(Token(SyntaxKind.PublicKeyword), Token(SyntaxKind.ConstKeyword));

        static readonly TypeSyntax TagsTypeSyntax = Emitter.TagsTypeSyntax;
        static readonly TypeSyntax QueryTypeSyntax = Emitter.QueryTypeSyntax;
        static readonly TypeSyntax QueryItemTypeSyntax = Emitter.QueryItemTypeSyntax;
        static readonly TypeSyntax ProjectionIdTypeSyntax = ParseTypeName(Constants.ProjectionIdTypeFullName);
        static readonly TypeSyntax ProjectorIdTypeSyntax = Emitter.ProjectoIdTypeSyntax;
        static readonly TypeSyntax EventTypesType = ParseTypeName("global::Filin.EventTypes");
        static readonly TypeSyntax DcbEventSequencedType = ParseTypeName("global::Filin.DcbEventSequenced");
        static readonly TypeSyntax ExceptionType = ParseTypeName("global::System.ArgumentException");
        static readonly TypeSyntax MediatorExceptionType = ParseTypeName("global::Filin.MediatorException");
        static readonly TypeSyntax ArgumentOutOfRangeExceptionType = ParseTypeName("global::System.ArgumentOutOfRangeException");
        static readonly TypeSyntax StringBuilderType = ParseTypeName("global::System.Text.StringBuilder");
        static readonly TypeSyntax IntType = PredefinedType(Token(SyntaxKind.IntKeyword));
        static readonly TypeSyntax StringType = PredefinedType(Token(SyntaxKind.StringKeyword));
        static readonly TypeSyntax ListOfStringType = ParseTypeName("global::System.Collections.Generic.List<string>");
        static readonly TypeSyntax ListOfEventTypeType = ParseTypeName("global::System.Collections.Generic.List<global::Filin.EventType>");
        static readonly TypeSyntax ListOfTagType = ParseTypeName("global::System.Collections.Generic.List<global::Filin.Tag>");
        static readonly TypeSyntax ListOfQueryItemType = ParseTypeName("global::System.Collections.Generic.List<global::Filin.DcbQueryItem>");
        static readonly TypeSyntax ChainProjectionParametersType = ParseTypeName("(string Target, string Source)[]");
        static readonly ExpressionSyntax StringComparisonOrdinal = ParseTypeName("global::System.StringComparison").Member("Ordinal");

        internal void Emit(SourceProductionContext context, ImmutableArray<ChainDescriptor> chains)
        {
            if (chains is { IsDefaultOrEmpty: true })
            {
                return;
            }

            var eligible = chains
                .Where(chain =>
                    chain.IsValid &&
                    chain.ProjectorId.Length > 0 &&
                    chain.StateType is not null &&
                    PartialTypeHelper.IsPartialChain(chain.TargetType.Type, context.CancellationToken))
                .ToImmutableArray();

            if (eligible is { IsDefaultOrEmpty: true })
            {
                return;
            }

            context.CancellationToken.ThrowIfCancellationRequested();

            var namespaces = Emitter
                .GenerateClassHeirerarhyCore(eligible.Select(static chain => (chain.TargetType, chain)), MembersFactory, context.CancellationToken)
                .ToList();

            var helper = BuildChainsGeneratedClass();

            var compilationUnit = CompilationUnit()
                .AddMembers(helper)
                .AddMembers([.. namespaces])
                .WithLeadingTrivia(Emitter.HeaderSyntaxTriviaList)
                .NormalizeWhitespace();

            context.CancellationToken.ThrowIfCancellationRequested();

            var sourceText = SourceText.From(compilationUnit.ToFullString(), Encoding.UTF8);
            context.AddSource("Chains.g.cs", sourceText);
        }

        static IEnumerable<MemberDeclarationSyntax> MembersFactory((ObjectSpec TargetType, ChainDescriptor Model) tuple)
        {
            var descriptor = tuple.Model;
            var members = new List<MemberDeclarationSyntax>
            {
                BuildStageCountField(descriptor),
                BuildGetQuery(descriptor),
                BuildGetProjectionId(descriptor),
                BuildGetStageQuery(descriptor),
                BuildProjectSingle(descriptor),
                BuildProjectState(descriptor),
            };

            foreach (var stage in descriptor.Stages)
            {
                members.Add(BuildStageBuilder(descriptor, stage));
                members.Add(BuildProjectStageHelper(descriptor, stage));
            }

            return members;
        }

        static ClassDeclarationSyntax BuildChainsGeneratedClass() =>
            ClassDeclaration(
                attributeLists: default,
                modifiers: TokenList(Token(SyntaxKind.FileKeyword), Token(SyntaxKind.StaticKeyword)),
                identifier: Identifier(ChainsGeneratedTypeName),
                typeParameterList: null,
                parameterList: null,
                baseList: null,
                constraintClauses: default,
                members: List<MemberDeclarationSyntax>(
                [
                    BuildReadChainCommandTagValues(),
                    BuildCreateChainMissingTagException(),
                    BuildCreateChainProjectionId(),
                    BuildCreateChainQueryItem(),
                ]));

        static MethodDeclarationSyntax BuildReadChainCommandTagValues()
        {
            var tag = Id("tag");
            var raw = Id("raw");
            var prefix = Id("prefix");
            var values = Id("values");

            return Method(
                "ReadChainCommandTagValues",
                ListOfStringType,
                InternalStaticModifiers,
                [Param(TagsTypeSyntax, "tags"), Param(StringType, "sourceTagName")],
                [
                    LocalVar(prefix, BinaryExpression(SyntaxKind.AddExpression, Id("sourceTagName"), StringLiteral(":"))),
                    LocalVar(values, New(ListOfStringType)),
                    ForEachStatement(
                        IdentifierName("var"),
                        Identifier("tag"),
                        Id("tags"),
                        StmtBlock(
                        [
                            LocalVar(raw, tag.Member("Value")),
                            IfStatement(
                                Invoke(raw.Member("StartsWith"), prefix, StringComparisonOrdinal),
                                StmtBlock(
                                [
                                    AddToList(values, Invoke(raw.Member("Substring"), prefix.Member("Length"))),
                                ])),
                        ])),
                    IfStatement(
                        BinaryExpression(SyntaxKind.EqualsExpression, values.Member("Count"), IntLiteral(0)),
                        StmtBlock(
                        [
                            ThrowStatement(Invoke(Id("CreateChainMissingTagException"), prefix, Id("tags"))),
                        ])),
                    ReturnStatement(values),
                ]);
        }

        static MethodDeclarationSyntax BuildCreateChainMissingTagException()
        {
            var exception = Id("ex");
            var tags = Id("tags");

            return Method(
                "CreateChainMissingTagException",
                ExceptionType,
                InternalStaticModifiers,
                [Param(StringType, "sourcePrefix"), Param(TagsTypeSyntax, "tags")],
                [
                    LocalVar(
                        exception,
                        New(
                            ExceptionType,
                            BinaryExpression(SyntaxKind.AddExpression, StringLiteral("Required tag started with "), Id("sourcePrefix")),
                            NameOf(tags))),
                    ExpressionStatement(
                        AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            ElementAccessExpression(
                                exception.Member("Data"),
                                BracketedArgumentList(SingletonSeparatedList(Argument(StringLiteral("TagParameter"))))),
                            Id("sourcePrefix"))),
                    ExpressionStatement(
                        AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            ElementAccessExpression(
                                exception.Member("Data"),
                                BracketedArgumentList(SingletonSeparatedList(Argument(StringLiteral("Tags"))))),
                            Invoke(tags.Member("ToString")))),
                    ReturnStatement(exception),
                ]);
        }

        static MethodDeclarationSyntax BuildCreateChainProjectionId()
        {
            var builder = Id("builder");
            var tags = Id("tags");

            return Method(
                "CreateChainProjectionId",
                ProjectionIdTypeSyntax,
                InternalStaticModifiers,
                [
                    Param(ProjectorIdTypeSyntax, "projectorId"),
                    Param(TagsTypeSyntax, "tags"),
                    Param(ChainProjectionParametersType, "parameters"),
                ],
                [
                    LocalVar(builder, New(StringBuilderType)),
                    ForEachVariableStatement(
                        DeclarationExpression(
                            IdentifierName("var"),
                            ParenthesizedVariableDesignation().AddVariables(
                                SingleVariableDesignation(Identifier("target")),
                                SingleVariableDesignation(Identifier("source")))),
                        Id("parameters"),
                        StmtBlock(
                        [
                            LocalVar(Id("sourcePrefix"), BinaryExpression(SyntaxKind.AddExpression, Id("source"), StringLiteral(":"))),
                            LocalVar(Id("targetPrefix"), BinaryExpression(SyntaxKind.AddExpression, Id("target"), StringLiteral(":"))),
                            LocalVar(Id("found"), LiteralExpression(SyntaxKind.FalseLiteralExpression)),
                            ForEachStatement(
                                IdentifierName("var"),
                                Identifier("tag"),
                                tags,
                                StmtBlock(
                                [
                                    LocalVar(Id("raw"), Id("tag").Member("Value")),
                                    IfStatement(
                                        Invoke(
                                            Id("raw").Member("StartsWith"),
                                            Id("sourcePrefix"),
                                            StringComparisonOrdinal),
                                        StmtBlock(
                                        [
                                            IfStatement(
                                                BinaryExpression(SyntaxKind.GreaterThanExpression, builder.Member("Length"), IntLiteral(0)),
                                                StmtBlock(
                                                [
                                                    ExpressionStatement(
                                                        Invoke(
                                                            builder.Member("Append"),
                                                            LiteralExpression(SyntaxKind.CharacterLiteralExpression, Literal('&')))),
                                                ])),
                                            ExpressionStatement(Invoke(builder.Member("Append"), Id("targetPrefix"))),
                                            ExpressionStatement(
                                                Invoke(
                                                    builder.Member("Append"),
                                                    Invoke(Id("raw").Member("Substring"), Id("sourcePrefix").Member("Length")))),
                                            ExpressionStatement(
                                                AssignmentExpression(
                                                    SyntaxKind.SimpleAssignmentExpression,
                                                    Id("found"),
                                                    LiteralExpression(SyntaxKind.TrueLiteralExpression))),
                                        ])),
                                ])),
                            IfStatement(
                                PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, Id("found")),
                                StmtBlock(
                                [
                                    ThrowStatement(Invoke(Id("CreateChainMissingTagException"), Id("sourcePrefix"), tags)),
                                ])),
                        ])),
                    IfStatement(
                        BinaryExpression(SyntaxKind.EqualsExpression, builder.Member("Length"), IntLiteral(0)),
                        StmtBlock(
                        [
                            ReturnStatement(
                                New(
                                    ProjectionIdTypeSyntax,
                                    Id("projectorId"),
                                    DefaultExpression(ParseTypeName(Constants.IdSpanTypeFullName)))),
                        ])),
                    ReturnStatement(
                        New(
                            ProjectionIdTypeSyntax,
                            Id("projectorId"),
                            New(
                                ParseTypeName(Constants.IdSpanTypeFullName),
                                Invoke(builder.Member("ToString"))))),
                ]);
        }

        static MethodDeclarationSyntax BuildCreateChainQueryItem()
        {
            var parameters = ParameterList(SeparatedList(
            [
                Param(ListOfEventTypeType, "eventTypes"),
                Param(ListOfTagType, "tags"),
            ]));

            return MethodDeclaration(
                attributeLists: default,
                modifiers: InternalStaticModifiers,
                returnType: QueryItemTypeSyntax,
                explicitInterfaceSpecifier: null,
                identifier: Identifier("CreateChainQueryItem"),
                typeParameterList: null,
                constraintClauses: default,
                parameterList: parameters,
                body: null,
                expressionBody: ArrowExpressionClause(
                    ImplicitObjectCreationExpression(
                        ArgumentList(SeparatedList(
                        [
                            Argument(New(EventTypesType, Invoke(Id("eventTypes").Member("ToArray")))),
                            Argument(New(TagsTypeSyntax, Invoke(Id("tags").Member("ToArray")))),
                        ])),
                        null)),
                semicolonToken: Token(SyntaxKind.SemicolonToken));
        }

        static FieldDeclarationSyntax BuildStageCountField(ChainDescriptor descriptor) =>
            FieldDeclaration(
                attributeLists: default,
                modifiers: ConstPublicModifiers,
                declaration: VariableDeclaration(
                    IntType,
                    SingletonSeparatedList(
                        VariableDeclarator(
                            Identifier(Constants.ChainStageCountProperty),
                            null,
                            EqualsValueClause(IntLiteral(descriptor.Stages.Length))))));

        static MethodDeclarationSyntax BuildGetQuery(ChainDescriptor descriptor)
        {
            var statements = new List<StatementSyntax>
            {
                LocalVar(Id("query"), DefaultExpression(QueryTypeSyntax)),
            };

            foreach (var stage in descriptor.Stages.Where(static stage => stage.IsRoot).OrderBy(static stage => stage.Stage))
            {
                statements.Add(
                    ExpressionStatement(
                        AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            Id("query"),
                            Invoke(
                                Id("query").Member("Or"),
                                Invoke(
                                    Id("GetStageQuery"),
                                    IntLiteral(stage.Stage),
                                    Id("tags"),
                                    LiteralExpression(SyntaxKind.DefaultLiteralExpression))))));
            }

            statements.Add(ReturnStatement(Id("query")));

            return Method(
                "GetQuery",
                QueryTypeSyntax,
                PublicStaticModifiers,
                [Param(TagsTypeSyntax, "tags")],
                statements);
        }

        static MethodDeclarationSyntax BuildGetProjectionId(ChainDescriptor descriptor)
        {
            var pairs = descriptor.Stages
                .SelectMany(static stage => stage.TagSources)
                .Where(static source => source.Kind == ChainTagSourceKind.Command)
                .Select(static source => (Target: source.TagParameter, Source: source.CommandTagName ?? source.TagParameter))
                .Distinct()
                .OrderBy(static pair => pair.Target, StringComparer.Ordinal)
                .ThenBy(static pair => pair.Source, StringComparer.Ordinal)
                .ToArray();

            var statement = pairs.Length == 0
                ? ReturnStatement(
                    New(
                        ProjectionIdTypeSyntax,
                        Id(Constants.ProjectorIdProperty),
                        DefaultExpression(ParseTypeName(Constants.IdSpanTypeFullName))))
                : ReturnStatement(
                    Invoke(
                        Id(ChainsGeneratedTypeName).Member("CreateChainProjectionId"),
                        Id(Constants.ProjectorIdProperty),
                        Id("tags"),
                        ArrayCreationExpression(
                            (ArrayTypeSyntax)ChainProjectionParametersType,
                            InitializerExpression(
                                SyntaxKind.ArrayInitializerExpression,
                                SeparatedList<ExpressionSyntax>(
                                    pairs.Select(static pair => TupleExpression(
                                        SeparatedList<ArgumentSyntax>(
                                        [
                                            Argument(StringLiteral(pair.Target)),
                                            Argument(StringLiteral(pair.Source)),
                                        ]))))))));

            return Method(
                "GetProjectionId",
                ProjectionIdTypeSyntax,
                PublicStaticModifiers,
                [Param(TagsTypeSyntax, "tags")],
                [statement]);
        }

        static MethodDeclarationSyntax BuildGetStageQuery(ChainDescriptor descriptor)
        {
            var sections = new List<SwitchSectionSyntax>();

            foreach (var stage in descriptor.Stages.OrderBy(static stage => stage.Stage))
            {
                sections.Add(
                    SwitchSection(
                        SingletonList<SwitchLabelSyntax>(CaseSwitchLabel(IntLiteral(stage.Stage))),
                        SingletonList<StatementSyntax>(ReturnStatement(Invoke(Id(StageBuilderName(stage)), Id("commandTags"), Id("state"))))));
            }

            sections.Add(
                SwitchSection(
                    SingletonList<SwitchLabelSyntax>(DefaultSwitchLabel()),
                    SingletonList<StatementSyntax>(
                        ThrowStatement(
                            New(
                                ArgumentOutOfRangeExceptionType,
                                NameOf(Id("stage")))))));

            return Method(
                "GetStageQuery",
                QueryTypeSyntax,
                PublicStaticModifiers,
                [
                    Param(IntType, "stage"),
                    Param(TagsTypeSyntax, "commandTags"),
                    Param(NullableStateType(descriptor), "state"),
                ],
                [SwitchStatement(Id("stage"), List(sections))]);
        }

        static MethodDeclarationSyntax BuildStageBuilder(ChainDescriptor descriptor, ChainStageModel stage)
        {
            var statements = new List<StatementSyntax>();

            if (!stage.IsRoot)
            {
                statements.Add(
                    IfStatement(
                        IsNull(Id("state")),
                        StmtBlock(
                        [
                            ReturnStatement(LiteralExpression(SyntaxKind.DefaultLiteralExpression)),
                        ])));
            }

            var sources = stage.TagSources.ToArray();
            var sourceIndex = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var sourceIndexValue = 0; sourceIndexValue < sources.Length; sourceIndexValue++)
            {
                sourceIndex[sources[sourceIndexValue].TagParameter] = sourceIndexValue;
            }

            for (var sourceIndexValue = 0; sourceIndexValue < sources.Length; sourceIndexValue++)
            {
                var source = sources[sourceIndexValue];
                var valuesVar = "chainValues" + sourceIndexValue.ToString(CultureInfo.InvariantCulture);
                statements.Add(LocalVar(Id(valuesVar), New(ListOfStringType)));

                if (source.Kind == ChainTagSourceKind.Command)
                {
                    statements[statements.Count - 1] = LocalVar(
                        Id(valuesVar),
                        Invoke(
                            Id(ChainsGeneratedTypeName).Member("ReadChainCommandTagValues"),
                            Id("commandTags"),
                            StringLiteral(source.CommandTagName ?? source.TagParameter)));
                }
                else
                {
                    var sourceStage = descriptor.Stages.First(item => item.Stage == source.FromStage);
                    AppendDerivedSource(statements, sourceStage, source, sourceIndexValue, valuesVar);
                }
            }

            statements.Add(LocalVar(Id("items"), New(ListOfQueryItemType)));

            for (var itemIndex = 0; itemIndex < stage.QueryItems.Length; itemIndex++)
            {
                AppendQueryItemStatements(statements, stage.QueryItems[itemIndex], itemIndex, sourceIndex);
            }

            statements.Add(ReturnStatement(QueryFromItems()));

            return Method(
                StageBuilderName(stage),
                QueryTypeSyntax,
                PrivateStaticModifiers,
                [Param(TagsTypeSyntax, "commandTags"), Param(NullableStateType(descriptor), "state")],
                statements);
        }

        static void AppendDerivedSource(
            List<StatementSyntax> statements,
            ChainStageModel sourceStage,
            ChainTagSourceModel source,
            int index,
            string valuesVar)
        {
            var suffix = index.ToString(CultureInfo.InvariantCulture);
            var sourceVar = "chainSource" + suffix;
            var sourceAccess = Id("state").Member(sourceStage.StateProperty);
            var derivedBody = new List<StatementSyntax>();
            AppendDerivedProperty(derivedBody, source, index, valuesVar, Id(sourceVar));

            if (sourceStage.StatePropertyIsReferenceType || sourceStage.StatePropertyIsNullableValueType)
            {
                statements.Add(IfStatement(IsPatternVariable(sourceAccess, sourceVar), StmtBlock(derivedBody)));
            }
            else
            {
                statements.Add(LocalVar(Id(sourceVar), sourceAccess));
                statements.AddRange(derivedBody);
            }
        }

        static void AppendDerivedProperty(
            List<StatementSyntax> statements,
            ChainTagSourceModel source,
            int index,
            string valuesVar,
            ExpressionSyntax sourceVar)
        {
            var suffix = index.ToString(CultureInfo.InvariantCulture);
            var propertyAccess = sourceVar.Member(source.FromStateProperty!);

            if (!source.ValueType.IsCollection)
            {
                var valueVar = "chainValue" + suffix;

                if (source.ValueType.ValueIsNullableValueType || source.ValueType.ValueIsReferenceType)
                {
                    statements.Add(
                        IfStatement(
                            IsPatternVariable(propertyAccess, valueVar),
                            StmtBlock(
                            [
                                AddToList(Id(valuesVar), Interpolated(Id(valueVar))),
                            ])));
                }
                else
                {
                    statements.Add(LocalVar(Id(valueVar), propertyAccess));
                    statements.Add(AddToList(Id(valuesVar), Interpolated(Id(valueVar))));
                }

                return;
            }

            var collectionVar = "chainCollection" + suffix;
            var itemVar = "chainItem" + suffix;
            var elementVar = "chainElement" + suffix;
            var foreachBody = new List<StatementSyntax>();

            if (source.ValueType.ElementIsNullableValueType || source.ValueType.ElementIsReferenceType)
            {
                foreachBody.Add(
                    IfStatement(
                        IsPatternVariable(Id(itemVar), elementVar),
                        StmtBlock(
                        [
                            AddToList(Id(valuesVar), Interpolated(Id(elementVar))),
                        ])));
            }
            else
            {
                foreachBody.Add(AddToList(Id(valuesVar), Interpolated(Id(itemVar))));
            }

            StatementSyntax loop = ForEachStatement(
                IdentifierName("var"),
                Identifier(itemVar),
                Id(collectionVar),
                StmtBlock(foreachBody));

            if (source.ValueType.CollectionIsImmutableArray)
            {
                loop = IfStatement(
                    PrefixUnaryExpression(
                        SyntaxKind.LogicalNotExpression,
                        Id(collectionVar).Member("IsDefaultOrEmpty")),
                    StmtBlock([loop]));
            }

            if (source.ValueType.ValueIsNullableValueType)
            {
                statements.Add(IfStatement(IsPatternVariable(propertyAccess, collectionVar), StmtBlock([loop])));
            }
            else if (source.ValueType.ValueIsReferenceType)
            {
                statements.Add(LocalVar(Id(collectionVar), propertyAccess));
                statements.Add(
                    IfStatement(
                        IsNotNull(Id(collectionVar)),
                        StmtBlock([loop])));
            }
            else
            {
                statements.Add(LocalVar(Id(collectionVar), propertyAccess));
                statements.Add(loop);
            }
        }

        static void AppendQueryItemStatements(
            List<StatementSyntax> statements,
            ChainQueryItemModel item,
            int index,
            Dictionary<string, int> sourceIndex)
        {
            var suffix = index.ToString(CultureInfo.InvariantCulture);

            if (item.IsFanOut && item.TagParameters.Length == 1)
            {
                var parameter = item.TagParameters[0];
                if (!sourceIndex.TryGetValue(parameter, out var fanOutSourceIndex))
                {
                    return;
                }

                var fanOutVar = "chainFanOut" + suffix;
                var body = new List<StatementSyntax>();
                AppendItemDeclaration(body, item, suffix, parameter, fanOutVar);
                body.Add(AddQueryItemStatement(suffix));

                statements.Add(
                    ForEachStatement(
                        IdentifierName("var"),
                        Identifier(fanOutVar),
                        Id("chainValues" + fanOutSourceIndex.ToString(CultureInfo.InvariantCulture)),
                        StmtBlock(body)));

                return;
            }

            var conditions = new List<ExpressionSyntax>();
            foreach (var parameter in item.TagParameters)
            {
                if (!sourceIndex.TryGetValue(parameter, out var parameterSourceIndex))
                {
                    return;
                }

                conditions.Add(
                    BinaryExpression(
                        SyntaxKind.GreaterThanExpression,
                        Id("chainValues" + parameterSourceIndex.ToString(CultureInfo.InvariantCulture)).Member("Count"),
                        IntLiteral(0)));
            }

            var innerStatements = new List<StatementSyntax>();
            AppendItemDeclaration(innerStatements, item, suffix, null, null);

            for (var parameterIndex = 0; parameterIndex < item.TagParameters.Length; parameterIndex++)
            {
                var parameter = item.TagParameters[parameterIndex];
                var parameterSourceIndex = sourceIndex[parameter];
                var valueVar = "chainValue" + suffix + "_" + parameterIndex.ToString(CultureInfo.InvariantCulture);
                var addTag = AddToList(
                    Id("chainTags" + suffix),
                    BinaryExpression(
                        SyntaxKind.AddExpression,
                        StringLiteral(parameter + ":"),
                        Id(valueVar)));

                innerStatements.Add(
                    ForEachStatement(
                        IdentifierName("var"),
                        Identifier(valueVar),
                        Id("chainValues" + parameterSourceIndex.ToString(CultureInfo.InvariantCulture)),
                        StmtBlock([addTag])));
            }

            innerStatements.Add(AddQueryItemStatement(suffix));

            if (conditions.Count > 0)
            {
                var condition = conditions[0];
                for (var conditionIndex = 1; conditionIndex < conditions.Count; conditionIndex++)
                {
                    condition = BinaryExpression(SyntaxKind.LogicalAndExpression, condition, conditions[conditionIndex]);
                }

                statements.Add(IfStatement(condition, StmtBlock(innerStatements)));
            }
            else
            {
                statements.AddRange(innerStatements);
            }
        }

        static void AppendItemDeclaration(
            List<StatementSyntax> statements,
            ChainQueryItemModel item,
            string suffix,
            string? fanOutParameter,
            string? fanOutValueVar)
        {
            var eventsVar = "chainEvents" + suffix;
            var tagsVar = "chainTags" + suffix;

            statements.Add(LocalVar(Id(eventsVar), New(ListOfEventTypeType)));

            foreach (var eventType in item.EventTypes)
            {
                statements.Add(AddToList(Id(eventsVar), StringLiteral(eventType)));
            }

            statements.Add(LocalVar(Id(tagsVar), New(ListOfTagType)));

            foreach (var fixedTag in item.FixedTags)
            {
                statements.Add(AddToList(Id(tagsVar), StringLiteral(fixedTag)));
            }

            if (fanOutParameter is not null && fanOutValueVar is not null)
            {
                statements.Add(
                    AddToList(
                        Id(tagsVar),
                        BinaryExpression(
                            SyntaxKind.AddExpression,
                            StringLiteral(fanOutParameter + ":"),
                            Id(fanOutValueVar))));
            }
        }

        static MethodDeclarationSyntax BuildProjectSingle(ChainDescriptor descriptor)
        {
            var stateTypeName = StateTypeName(descriptor);
            var wildcardStage = descriptor.Stages.FirstOrDefault(static stage => stage.AllowsAnyEventType);
            var statements = new List<StatementSyntax>();

            if (wildcardStage is not null)
            {
                statements.Add(
                    ReturnStatement(
                        NewStateWithProperty(
                            stateTypeName,
                            wildcardStage.StateProperty,
                            Invoke(ParseTypeName(wildcardStage.ProjectorType.FullName).Member("Project"), Id("domainEvent")))));
            }
            else
            {
                var cases = descriptor.Stages
                    .SelectMany(stage => stage.EventTypes.Select(eventType => (EventType: eventType, Stage: stage)))
                    .ToArray();

                statements.Add(
                    cases.Length == 0
                        ? UnhandledEventThrow(descriptor)
                        : BuildProjectSwitch(
                            descriptor,
                            cases,
                            stage => ReturnStatement(
                                NewStateWithProperty(
                                    stateTypeName,
                                    stage.StateProperty,
                                    Invoke(ParseTypeName(stage.ProjectorType.FullName).Member("Project"), Id("domainEvent"))))));
            }

            return Method(
                "Project",
                ParseTypeName(stateTypeName),
                PublicStaticModifiers,
                [Param(DcbEventSequencedType, "domainEvent")],
                statements);
        }

        static MethodDeclarationSyntax BuildProjectState(ChainDescriptor descriptor)
        {
            var stateTypeName = StateTypeName(descriptor);
            var wildcardStage = descriptor.Stages.FirstOrDefault(static stage => stage.AllowsAnyEventType);
            var statements = new List<StatementSyntax>();

            if (wildcardStage is not null)
            {
                statements.Add(
                    ReturnStatement(
                        Invoke(
                            Id(ProjectStageHelperName(wildcardStage)),
                            Id("domainEvent"),
                            Id("state"))));
            }
            else
            {
                var cases = descriptor.Stages
                    .SelectMany(stage => stage.EventTypes.Select(eventType => (EventType: eventType, Stage: stage)))
                    .ToArray();

                statements.Add(
                    cases.Length == 0
                        ? UnhandledEventThrow(descriptor)
                        : BuildProjectSwitch(
                            descriptor,
                            cases,
                            stage => ReturnStatement(
                                Invoke(
                                    Id(ProjectStageHelperName(stage)),
                                    Id("domainEvent"),
                                    Id("state")))));
            }

            return Method(
                "Project",
                ParseTypeName(stateTypeName),
                PublicStaticModifiers,
                [
                    Param(DcbEventSequencedType, "domainEvent"),
                    Param(ParseTypeName(stateTypeName), "state"),
                ],
                statements);
        }

        static SwitchStatementSyntax BuildProjectSwitch(
            ChainDescriptor descriptor,
            IEnumerable<(string EventType, ChainStageModel Stage)> cases,
            Func<ChainStageModel, StatementSyntax> caseStatementFactory)
        {
            var sections = new List<SwitchSectionSyntax>();

            foreach (var (eventType, stage) in cases)
            {
                sections.Add(
                    SwitchSection(
                        SingletonList<SwitchLabelSyntax>(CaseSwitchLabel(StringLiteral(eventType))),
                        SingletonList(caseStatementFactory(stage))));
            }

            sections.Add(
                SwitchSection(
                    SingletonList<SwitchLabelSyntax>(DefaultSwitchLabel()),
                    SingletonList(UnhandledEventThrow(descriptor))));

            return SwitchStatement(
                Id("domainEvent").Member("Event").Member("EventType").Member("Value"),
                List(sections));
        }

        static StatementSyntax UnhandledEventThrow(ChainDescriptor descriptor)
        {
            var message = BinaryExpression(
                SyntaxKind.AddExpression,
                BinaryExpression(
                    SyntaxKind.AddExpression,
                    BinaryExpression(
                        SyntaxKind.AddExpression,
                        BinaryExpression(
                            SyntaxKind.AddExpression,
                            StringLiteral("Event type '"),
                            Id("domainEvent").Member("Event").Member("EventType")),
                        StringLiteral("' is not handled by chained projector '")),
                    StringLiteral(descriptor.ProjectorId)),
                StringLiteral("'."));

            return ThrowStatement(New(MediatorExceptionType, message));
        }

        static MethodDeclarationSyntax BuildProjectStageHelper(ChainDescriptor descriptor, ChainStageModel stage)
        {
            var stateTypeName = StateTypeName(descriptor);
            var statementList = new List<StatementSyntax>();
            var needsNullCheck = stage.StatePropertyIsReferenceType || stage.StatePropertyIsNullableValueType;

            if (needsNullCheck)
            {
                var currentVar = "chainCurrentState";
                statementList.Add(
                    IfStatement(
                        IsPatternVariable(Id("state").Member(stage.StateProperty), currentVar),
                        StmtBlock(
                        [
                            ReturnStatement(
                                ComposeStateExpression(
                                    descriptor,
                                    stage,
                                    Invoke(
                                        ParseTypeName(stage.ProjectorType.FullName).Member("Project"),
                                        Id("domainEvent"),
                                        Id(currentVar)))),
                        ])));
                statementList.Add(
                    ReturnStatement(
                        ComposeStateExpression(
                            descriptor,
                            stage,
                            Invoke(
                                ParseTypeName(stage.ProjectorType.FullName).Member("Project"),
                                Id("domainEvent")))));
            }
            else
            {
                statementList.Add(
                    ReturnStatement(
                        ComposeStateExpression(
                            descriptor,
                            stage,
                            Invoke(
                                ParseTypeName(stage.ProjectorType.FullName).Member("Project"),
                                Id("domainEvent"),
                                Id("state").Member(stage.StateProperty)))));
            }

            return Method(
                ProjectStageHelperName(stage),
                ParseTypeName(stateTypeName),
                PrivateStaticModifiers,
                [
                    Param(DcbEventSequencedType, "domainEvent"),
                    Param(ParseTypeName(stateTypeName), "state"),
                ],
                statementList);
        }

        static ExpressionSyntax ComposeStateExpression(
            ChainDescriptor descriptor,
            ChainStageModel targetStage,
            ExpressionSyntax nextExpression)
        {
            var stateType = descriptor.StateType!.Type;
            var targetProperty = IdentifierName(targetStage.StateProperty.ToIdentifier());

            if (stateType.IsRecord)
            {
                return WithExpression(
                    Id("state"),
                    InitializerExpression(
                        SyntaxKind.WithInitializerExpression,
                        SeparatedList<ExpressionSyntax>(
                        [
                            AssignmentExpression(
                                SyntaxKind.SimpleAssignmentExpression,
                                targetProperty,
                                nextExpression),
                        ])));
            }

            var assignments = new List<ExpressionSyntax>
            {
                AssignmentExpression(
                    SyntaxKind.SimpleAssignmentExpression,
                    targetProperty,
                    nextExpression),
            };

            foreach (var property in GetCompositeProperties(stateType))
            {
                if (string.Equals(property.Name, targetStage.StateProperty, StringComparison.Ordinal))
                {
                    continue;
                }

                assignments.Add(
                    AssignmentExpression(
                        SyntaxKind.SimpleAssignmentExpression,
                        IdentifierName(property.Name.ToIdentifier()),
                        Id("state").Member(property.Name)));
            }

            return ObjectCreationExpression(
                ParseTypeName(StateTypeName(descriptor)),
                argumentList: null,
                InitializerExpression(
                    SyntaxKind.ObjectInitializerExpression,
                    SeparatedList(assignments)));
        }

        static IEnumerable<IPropertySymbol> GetCompositeProperties(INamedTypeSymbol stateType)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);

            for (var current = stateType; current is not null; current = current.BaseType)
            {
                foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
                {
                    if (property.IsStatic ||
                        property.IsIndexer ||
                        property.DeclaredAccessibility != Accessibility.Public ||
                        property.GetMethod is null ||
                        property.GetMethod.DeclaredAccessibility != Accessibility.Public ||
                        property.SetMethod is null ||
                        property.SetMethod.DeclaredAccessibility != Accessibility.Public ||
                        !seen.Add(property.Name))
                    {
                        continue;
                    }

                    yield return property;
                }
            }
        }

        static ExpressionSyntax NewStateWithProperty(
            string stateTypeName,
            string property,
            ExpressionSyntax value) =>
            ObjectCreationExpression(
                ParseTypeName(stateTypeName),
                argumentList: null,
                InitializerExpression(
                    SyntaxKind.ObjectInitializerExpression,
                    SeparatedList<ExpressionSyntax>(
                    [
                        AssignmentExpression(
                            SyntaxKind.SimpleAssignmentExpression,
                            IdentifierName(property.ToIdentifier()),
                            value),
                    ])));

        static ExpressionSyntax QueryFromItems() =>
            New(
                QueryTypeSyntax,
                CollectionExpression(
                    SingletonSeparatedList<CollectionElementSyntax>(
                        SpreadElement(Token(SyntaxKind.DotDotToken), Id("items")))));

        static MethodDeclarationSyntax Method(
            string name,
            TypeSyntax returnType,
            SyntaxTokenList modifiers,
            IEnumerable<ParameterSyntax> parameters,
            IEnumerable<StatementSyntax> statements) =>
            MethodDeclaration(
                attributeLists: default,
                modifiers: modifiers,
                returnType: returnType,
                explicitInterfaceSpecifier: null,
                identifier: Identifier(name),
                typeParameterList: null,
                constraintClauses: default,
                parameterList: ParameterList(SeparatedList(parameters)),
                body: StmtBlock(statements),
                expressionBody: null,
                semicolonToken: Token(SyntaxKind.None));

        static ParameterSyntax Param(TypeSyntax type, string name) =>
            Parameter(
                attributeLists: default,
                modifiers: default,
                type: type,
                identifier: Identifier(name),
                @default: null);

        static StatementSyntax LocalVar(ExpressionSyntax name, ExpressionSyntax initializer) =>
            LocalDeclarationStatement(
                VariableDeclaration(IdentifierName("var"))
                    .AddVariables(
                        VariableDeclarator(
                            (name as IdentifierNameSyntax)?.Identifier ?? throw new InvalidOperationException("Local variable name must be an identifier."),
                            null,
                            EqualsValueClause(initializer))));

        static StatementSyntax AddToList(ExpressionSyntax list, ExpressionSyntax value) =>
            ExpressionStatement(Invoke(list.Member("Add"), value));

        static StatementSyntax AddQueryItemStatement(string suffix) =>
            ExpressionStatement(
                Invoke(
                    Id("items").Member("Add"),
                    Invoke(
                        Id(ChainsGeneratedTypeName).Member("CreateChainQueryItem"),
                        Id("chainEvents" + suffix),
                        Id("chainTags" + suffix))));

        static ExpressionSyntax New(TypeSyntax type, params ExpressionSyntax[] arguments) =>
            ObjectCreationExpression(type, Args(arguments), null);

        static InvocationExpressionSyntax Invoke(ExpressionSyntax target, params ExpressionSyntax[] arguments) =>
            InvocationExpression(target, Args(arguments));

        static InvocationExpressionSyntax NameOf(ExpressionSyntax expression) =>
            InvocationExpression(IdentifierName("nameof"), Args(expression));

        static ArgumentListSyntax Args(params ExpressionSyntax[] arguments) =>
            ArgumentList(SeparatedList(arguments.Select(static argument => Argument(argument))));

        static BlockSyntax StmtBlock(IEnumerable<StatementSyntax> statements) =>
            Block(statements);

        static LiteralExpressionSyntax StringLiteral(string value) =>
            LiteralExpression(SyntaxKind.StringLiteralExpression, Literal(value));

        static LiteralExpressionSyntax IntLiteral(int value) =>
            LiteralExpression(SyntaxKind.NumericLiteralExpression, Literal(value));

        static InterpolatedStringExpressionSyntax Interpolated(ExpressionSyntax expression) =>
            InterpolatedStringExpression(Token(SyntaxKind.InterpolatedStringStartToken))
                .AddContents(Interpolation(expression));

        static IsPatternExpressionSyntax IsNull(ExpressionSyntax expression) =>
            IsPatternExpression(
                expression,
                ConstantPattern(LiteralExpression(SyntaxKind.NullLiteralExpression)));

        static IsPatternExpressionSyntax IsNotNull(ExpressionSyntax expression) =>
            IsPatternExpression(
                expression,
                UnaryPattern(
                    Token(SyntaxKind.NotKeyword),
                    ConstantPattern(LiteralExpression(SyntaxKind.NullLiteralExpression))));

        static IsPatternExpressionSyntax IsPatternVariable(ExpressionSyntax expression, string identifier) =>
            IsPatternExpression(
                expression,
                RecursivePattern()
                    .WithPropertyPatternClause(PropertyPatternClause())
                    .WithDesignation(SingleVariableDesignation(Identifier(identifier))));

        static IdentifierNameSyntax Id(string name) => IdentifierName(name.ToIdentifier());

        static TypeSyntax NullableStateType(ChainDescriptor descriptor) =>
            NullableType(ParseTypeName(StateTypeName(descriptor)));

        static string StateTypeName(ChainDescriptor descriptor) => descriptor.StateType!.Type.GetFullyQualifiedName();

        static string StageBuilderName(ChainStageModel stage) =>
            "BuildChainStage" + stage.Stage.ToString(CultureInfo.InvariantCulture) + "Query";

        static string ProjectStageHelperName(ChainStageModel stage) =>
            "ProjectChainStage" + stage.Stage.ToString(CultureInfo.InvariantCulture);
    }
}
