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
| `src/Filin.Abstractions/gen/Filin.CodeFixes/AttributeValueCodeFixHelper.cs` | TryRemoveValue, targetExpression, TryRemoveArrayElement, arrayExpression, updatedAttribute, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs` | targetExpression, version, cancellationToken, baseName, version, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs` | version, targetExpression, cancellationToken, baseName, MoveVersionToArgumentAsync, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidTagNameCodeFixProvider.cs` | IsFromArgument, newRoot, root, targetExpression, TryRemoveFromArgument, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs` | queryId, GetChangeQueryIdFixAllTitle |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs` | RegisterCodeFixesAsync, context, AddQueryEventTypesAsync, document, cancellationToken, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingQueryEventTypesCodeFixProvider.cs` | attributeClass, span, queryId, attribute, GetQueryAttributeName, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingQueryEventTypesFixAllProvider.cs` | QueryEventTypesAttributeName, context, QueryId, fix, QueryIdArgumentIndex, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixHelper.cs` | attributeName, AddAttribute, declaration, root, QueryEventTypesCodeFixHelper, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixProvider.cs` | constructor, targetExpression, targetExpression, targetExpression, constructor, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs` | isDynamic, targetType, attribute, cancellationToken, semanticModel, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs` | cancellationToken, value, TryGetDeclaration, Version, CanonicalName, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDeclarationAnalyzer.cs` | context, SupportedDiagnostics, eventTypeAttribute, AnalyzeAttribute, Initialize, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/InvalidProjectorNameAnalyzer.cs` | context, Initialize, SupportedDiagnostics, context, InvalidProjectorNameAnalyzer, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryAttributeSyntax.cs` | TryGetQueryIdArgument, queryId, constructor, constructor, queryIdArgument, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryEventTypesSyntax.cs` | GetParameter, GetEventTypeExpressions, constructor, expression, argument, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs` | AnalyzeAttribute, queryTagParametersAttribute, queryEventTypesAttribute, context, catalog |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs` | context, queryTagsAttribute, catalog, queryEventTypesAttribute, AnalyzeAttribute |
| `src/Filin.Abstractions/src/Annotations/QueryEventTypesAttribute.cs` | eventTypes, QueryEventTypesAttribute, QueryId, QueryEventTypesAttribute.<init>, EventTypes |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CodeFixTestHelper.cs` | source, index, name, name, GetAttributeConstructor, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs` | TryGetEventTagTarget_ResolvesTypePropertyParameterAndRejectsUnsupportedSyntax, GetAttributeValueExpression_ReturnsNullForMissingOrNamedOnlyArguments |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixGuardTests.cs` | TryApplyVersion_WhenAttributeHasNoArgumentList_ReturnsFalse |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs` | TryGetUInt32_RejectsUnsupportedOrNegativeValues, TryGetDeclaration_NonConstantOrInvalidNameAndVersion_ReturnsFalse, EventTypeAttributeSyntaxTests, TryGetDeclaration_ResolvesPositionalNamedAndOutOfOrderArguments, HasVersionParameter_DetectsUInt32ConstructorParameter, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixGuardTests.cs` | RemoveQueryEventTypeAsync_TargetOutsideAttribute_ReturnsSameDocument, TryMoveVersionToArgument_AttributeWithoutArgumentList_ReturnsFalse, MoveEventTypeVersionAsync_TargetNotArgument_ReturnsSameDocument, GetSyntaxTreeAsync, document, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixGuardTests.cs` | ChangeQueryId_InvalidArgumentIndexes_InsertsQueryIdArgument, document, TryGetQueryAttributeConstructor_UnresolvedAttribute_ReturnsFalse, MissingQueryEventTypesCodeFixProviderGuardTests, FindTargetAttribute_TokenSpanFallback_ReturnsAttribute, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs` | FixableDiagnosticIdsAndFixAll_AreConfigured |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixGuardTests.cs` | TryRemoveEventTypeFromRoot_TargetIsAttributeName_ReturnsFalse, TryRemoveEventTypeFromRoot_NonArrayArgumentTarget_ReturnsFalse, QueryEventTypesCodeFixHelperGuardTests, CreateModelWithoutFilin, GetAttributeName_WithoutFilinReference_ReturnsGlobalName, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs` | QueryEventTypesSyntax_GetParameter_HandlesNamedPositionalMissingAndEmptyConstructors, QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/TagCodeFixGuardTests.cs` | TryGetTargetKind_TargetIsAttributeName_ReturnsFalseFromIsFromArgument, AttributeValueCodeFixHelperGuardTests, TryRemoveAttributeFromRoot_AttributeOnLocalDeclaration_ReturnsFalse, TryRemoveValueFromRoot_AttributeWithoutArgumentList_ReturnsFalse, TryRemoveAttributeFromRoot_ParameterWithSharedList_RemovesOnlyTarget, ... |

## Entry Points

- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs::QuerySyntaxHelperTests.QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs::EventTypeAttributeSyntaxTests.TryGetDeclaration_ResolvesPositionalNamedAndOutOfOrderArguments`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs::QuerySyntaxHelperTests.QueryEventTypesSyntax_GetParameter_HandlesNamedPositionalMissingAndEmptyConstructors`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/CommandQueryEventTagAnalysisTests.cs::CommandQueryEventTagAnalysisTests.TryGetEventTagTarget_ResolvesTypePropertyParameterAndRejectsUnsupportedSyntax`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeAttributeSyntaxTests.cs::EventTypeAttributeSyntaxTests.TryGetUInt32_HandlesAllSupportedConstantTypes`

## Connected Communities

- **tests/Filin.Abstractions.Tests +8 dirs** (5 cross-edges)
- **Filin.Abstractions/gen · EventTypeNameValidation** (5 cross-edges)
- **Filin.Abstractions · GetString** (4 cross-edges)
- **Filin.Abstractions · GetAvailableQueryTags** (4 cross-edges)
- **Filin.Abstractions · QueryEventTypeSelection_Resolve…** (4 cross-edges)
- **Filin.Abstractions · UnmatchedQueryTagFixAllProvider** (4 cross-edges)
- **Filin.Abstractions · AnalyzeType** (2 cross-edges)
- **Filin.Abstractions · CommandQueryEventTagAnalysis** (2 cross-edges)
- **gen/Filin.Generators · Add** (2 cross-edges)
- **Filin.Abstractions · ApplyFixAsync · DuplicateEventTypeCodeFixProvider** (1 cross-edges)
- **Filin.Abstractions · CreateDiagnosticAsync** (1 cross-edges)
- **Filin.Abstractions · InvalidTagNameCodeFixProvider** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-233")
explore(operation:"context", task:"understand Filin.Abstractions · CodeFixTestHelper", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.Abstractions/tests/Filin.Generators.Tests/QuerySyntaxHelperTests.cs::QuerySyntaxHelperTests.QueryAttributeSyntax_HandlesMissingArgumentListNamedAndInvalidQueryIds"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
