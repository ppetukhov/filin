---
name: gortex-filin-abstractions-codefixtesthelper
description: "Work in the Filin.Abstractions · CodeFixTestHelper area — 333 symbols across 29 files (83% cohesion)"
---

# Filin.Abstractions · CodeFixTestHelper

333 symbols | 29 files | 83% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/AttributeValueCodeFixHelper.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidTagNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingQueryEventTypesCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingQueryEventTypesFixAllProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixHelper.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDeclarationAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/InvalidProjectorNameAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryAttributeSyntax.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryEventTypesSyntax.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs`
- `src/Filin.Abstractions/src/Annotations/QueryEventTypesAttribute.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/CodeFixTestHelper.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagCodeFixGuardTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/AttributeValueCodeFixHelper.cs` | updatedArray, becameEmpty, targetExpression, arrayExpression, attribute, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs` | document, baseName, root, document, targetExpression, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs` | targetExpression, cancellationToken, document, MoveVersionToArgumentAsync, version, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidTagNameCodeFixProvider.cs` | newRoot, attribute, root, constructor, IsFromArgument, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs` | queryId, GetChangeQueryIdFixAllTitle |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs` | AddQueryEventTypesAsync, cancellationToken, declaration, context, document, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingQueryEventTypesCodeFixProvider.cs` | RemoveAttributeAsync, GetQueryEventTypesAttributeName, attribute, cancellationToken, span, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingQueryEventTypesFixAllProvider.cs` | fix, QueryIdArgumentIndex, TryCreatePendingFix, TryParseOperation, QueryEventTypesAttributeName, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixHelper.cs` | declaration, queryId, attributeName, root, AddAttribute, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixProvider.cs` | TryRemoveArrayElement, updatedAttribute, root, targetExpression, constructor, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs` | isDynamic, GetAttributeValueExpression, cancellationToken, TryGetEventTagTarget, semanticModel, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs` | EventTypeAttributeSyntax, Name, VersionSpecified, eventTypeAttribute, EventTypeDeclarationSyntax, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDeclarationAnalyzer.cs` | Initialize, eventTypeAttribute, SupportedDiagnostics, EventTypeDeclarationAnalyzer, context, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/InvalidProjectorNameAnalyzer.cs` | AnalyzeAttribute, context, InvalidProjectorNameAnalyzer, Initialize, projectorIdAttribute, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryAttributeSyntax.cs` | TryGetQueryId, attribute, semanticModel, constructor, attribute, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryEventTypesSyntax.cs` | argumentIndex, argument, QueryEventTypesSyntax, expression, GetEventTypeExpressions, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs` | queryTagParametersAttribute, queryEventTypesAttribute, catalog, AnalyzeAttribute, context |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs` | queryEventTypesAttribute, AnalyzeAttribute, context, catalog, queryTagsAttribute |
| `src/Filin.Abstractions/src/Annotations/QueryEventTypesAttribute.cs` | QueryEventTypesAttribute.<init>, EventTypes, eventTypes, QueryEventTypesAttribute, QueryId |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CodeFixTestHelper.cs` | CodeFixTestHelper, FindAttribute, name, tree, model, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs` | GetAttributeValueExpression_ReturnsNullForMissingOrNamedOnlyArguments, TryGetEventTagTarget_ResolvesTypePropertyParameterAndRejectsUnsupportedSyntax |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixGuardTests.cs` | TryApplyVersion_WhenAttributeHasNoArgumentList_ReturnsFalse |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs` | HasVersionParameter_DetectsUInt32ConstructorParameter, TryGetUInt32_RejectsUnsupportedOrNegativeValues, TryGetDeclaration_ResolvesPositionalNamedAndOutOfOrderArguments, TryGetUInt32_HandlesAllSupportedConstantTypes, TryGetDeclaration_ForeignAttribute_ReturnsFalse, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixGuardTests.cs` | TryMoveVersionToArgument_AttributeWithoutArgumentList_ReturnsFalse, RemoveQueryEventTypeAsync_TargetOutsideAttribute_ReturnsSameDocument, document, MoveEventTypeVersionAsync_TargetNotArgument_ReturnsSameDocument, document, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixGuardTests.cs` | ChangeQueryId_InvalidArgumentIndexes_InsertsQueryIdArgument, AddQueryEventTypes_ParentNotTypeDeclaration_ReturnsNull, MissingQueryEventTypesCodeFixProviderGuardTests, document, FindTargetAttribute_SpanOutsideAttribute_ReturnsNull, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs` | FixableDiagnosticIdsAndFixAll_AreConfigured |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixGuardTests.cs` | TryRemoveEventTypeFromRoot_TargetOutsideAttribute_ReturnsFalse, FindTargetExpression_TokenSpanFallback_ReturnsEnclosingExpression, GetAttributeName_WithoutUsing_ReturnsFilinQualifiedName, TryRemoveEventTypeFromRoot_NonArrayArgumentTarget_ReturnsFalse, TryRemoveAttributeFromRoot_AttributeOnMethod_ReturnsFalse, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs` | QueryEventTypesSyntax_GetParameter_HandlesNamedPositionalMissingAndEmptyConstructors, QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagCodeFixGuardTests.cs` | TryRemoveValueFromRoot_ArrayInitializerWithoutTarget_ReturnsFalse, TryRemoveAttributeFromRoot_ParameterWithSharedList_RemovesOnlyTarget, TryRemoveValueFromRoot_ArrayWithoutInitializer_ReturnsFalse, AttributeValueCodeFixHelperGuardTests, TryRemoveFromArgument_NonFromNamedArgument_ReturnsFalse, ... |

## Entry Points

- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs::QuerySyntaxHelperTests.QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs::EventTypeAttributeSyntaxTests.TryGetDeclaration_ResolvesPositionalNamedAndOutOfOrderArguments`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs::QuerySyntaxHelperTests.QueryEventTypesSyntax_GetParameter_HandlesNamedPositionalMissingAndEmptyConstructors`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs::CommandQueryEventTagAnalysisTests.TryGetEventTagTarget_ResolvesTypePropertyParameterAndRejectsUnsupportedSyntax`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs::EventTypeAttributeSyntaxTests.TryGetUInt32_HandlesAllSupportedConstantTypes`

## Connected Communities

- **Filin.Abstractions/gen · EventTypeNameValidation** (5 cross-edges)
- **tests/Filin.Abstractions.Tests +7 dirs** (5 cross-edges)
- **Filin.Abstractions · UnmatchedQueryTagFixAllProvider** (4 cross-edges)
- **Filin.Abstractions · GetAvailableQueryTags** (4 cross-edges)
- **Filin.Abstractions · QueryEventTypeSelection_Resolve…** (4 cross-edges)
- **Filin.Abstractions · GetString** (4 cross-edges)
- **gen/Filin.Generators · Add** (2 cross-edges)
- **Filin.Abstractions · CommandQueryEventTagAnalysis** (2 cross-edges)
- **Filin.Abstractions · AnalyzeType** (2 cross-edges)
- **Filin.Abstractions · CreateDiagnosticAsync** (1 cross-edges)
- **Filin.Abstractions · ApplyFixAsync · DuplicateEventTypeCodeFixProvider** (1 cross-edges)
- **Filin.Abstractions · InvalidTagNameCodeFixProvider** (1 cross-edges)

## Chained Reads (issue #66)

Chained reads let a command or query derive later query tags from state read earlier in the same attempt (see `docs/en/chained-reads.md` and `docs/ru/chained-reads.md`):

- Contracts in `src/Filin.Abstractions/src`: `IChainedProjector<TState> : IProjector<TState>`, `[ChainedProjector]` (`Name`/`Version` only, no public `InMemoryOnly`), `[ChainStage]`, `[ChainStageTag]` (`FromStage`/`FromState`/`From`), `ReadResult`, and `IEventStore.ReadWithCheckpointAsync`.
- Generator and analyzers in `src/Filin.Abstractions/gen/Filin.Generators`: `CodeGenerator.ChainParser.cs` and `CodeGenerator.ChainEmitter.cs` emit `Chains.g.cs` with `ChainStageCount`, `GetStageQuery(int, Tags, TState?)`, `GetQuery`, `GetProjectionId`, stage-dispatched `Project`, `InMemoryOnly => true`, and type-manifest registration. The composite state must be an accessible non-abstract class/record class with a public parameterless constructor (struct/record struct is `FILIN206`); `GetStageQuery` returns an empty query for a null composite state and otherwise omits only query items affected by a missing source state/nullable scalar/empty collection (empty when no items remain, independent items preserved). New diagnostics `FILIN206` (invalid chained projector declaration), `FILIN207` (invalid chain stage tag source), `FILIN208` (duplicate event type across stages); adapted `FILIN203`/`FILIN204`/`FILIN205`/`FILIN401`/`FILIN403`/`FILIN404`/`FILIN501` (command tags are consumed only by command-sourced `[ChainStageTag]` entries).
- Runtime in `src/Filin/src`: `ChainStateLoader<TState>` under `StateManager.LoadStateAsync` runs stages to a fixed point (max 32 expansion iterations -> `MediatorException`), keeps per-stage `EventPosition`-ordered deduplicated buffers, reprojects a stage from its full buffer when new events arrive, unions accumulated queries monotonically, captures the first-read checkpoint as `HighWatermark`, and flags later events with `Position > highWatermark` as early conflicts without state. Chain loads bypass `LRUCache` and `IProjectionStore`; composite and stage chain state are never persisted.
- `CommandHandler` appends chain commands with `AppendCondition(accumulatedQuery, highWatermark)` and retries early or append conflicts through the existing bounded conflict loop (max 10 conflicts, `MediatorException("Too many conflicts")`); non-chain behavior is unchanged. `QueryHandler` loads chained `IQuery<T>` without checkpoint conflict checks or append conditions.
- PostgreSQL in `src/Filin.EventStore.Postgres/src`: `EventStore.ReadWithCheckpointAsync` uses the `dcb_read_events_with_checkpoint` SQL functions (filtering variadic overload and blind overload) from one statement snapshot; keep the packaged `PostgreSQL-EventStore.sql` and `postgres/init/11_init_event_store.sql` in sync.
- Reference example: `playground/LibraryLoans` `RenewLoan(CopyId, Now, Days)` with command-sourced copy stage and member/book stages derived from `CopyLoanState.BorrowerId`/`BookId`; `docs/en/examples/LibraryLoans.md` and `docs/ru/examples/LibraryLoans.md` describe the final API.

## How to Explore

```
analyze(operation:"communities", id:"community-235")
explore(operation:"context", task:"understand Filin.Abstractions · CodeFixTestHelper", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs::QuerySyntaxHelperTests.QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
