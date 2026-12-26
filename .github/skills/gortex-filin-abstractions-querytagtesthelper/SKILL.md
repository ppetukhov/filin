---
name: gortex-filin-abstractions-querytagtesthelper
description: "Work in the Filin.Abstractions · QueryTagTestHelper area — 158 symbols across 20 files (73% cohesion)"
---

# Filin.Abstractions · QueryTagTestHelper

158 symbols | 20 files | 73% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DeciderAttributeCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/FixAllGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidProjectorNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidTagNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagTestHelper.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCrossProjectGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedEventTypeCodeFixTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs` | GetFixAllProvider |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/MissingProjectorQueryEventTypesCodeFixProvider.cs` | MissingProjectorQueryEventTypesCodeFixProvider, GetFixAllProvider, FixableDiagnosticIds, AddQueryEventTypesEquivalenceKey |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs` | ReplaceEventTagEquivalenceKeyPrefix, RemoveEventTagEquivalenceKey, UnusedCommandQueryEventTagCodeFixProvider, GetFixAllProvider, FixableDiagnosticIds |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DeciderAttributeCodeFixTests.cs` | Text, FixResult, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixTests.cs` | scope, RemainingDiagnostics, ApplyFixAllAsync, diagnostics, document, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/FixAllGuardTests.cs` | scope, scope, QueryTagsFixAllProvider_RemovesUnmatchedTagAcrossScopes, QueryTagParametersFixAllProvider_RemovesUnmatchedParameterAcrossScopes, scope, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidProjectorNameCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidTagNameCodeFixTests.cs` | EmptyEventTag_OffersOnlyRemoveAction, GetDiagnosticsAsync, document |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingProjectorQueryEventTypesCodeFixTests.cs` | FixableDiagnosticIdsAndFixAll_AreConfigured, ProjectorMembers, Fix_UsesQualifiedAttribute_WhenFilinNamespaceIsNotImported, value, text, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingQueryEventTypesCodeFixTests.cs` | AddEmptyQueryEventTypes_KeepsQueryTags, FixAll_ChangeQueryIdOnlyAppliesWhereCandidateExists, text, FixAll_RemoveRemovesAllQueryAttributes, FixAll_AddsOnlyOneQueryEventTypesForSameTypeAndQueryId, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs` | Text, RemainingDiagnostics |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagCodeFixTests.cs` | FixAll_RemovesMultipleInvalidValuesFromSameAttribute, ApplyFixAsync, source, FixAll_RemovesMultipleInvalidValuesFromSameAttribute, FixAll_RemovesInvalidValuesAcrossDocument |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagTestHelper.cs` | source, document, RemainingDiagnostics, GetActionsAsync, document, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCodeFixTests.cs` | generatedSource, State, RemovePropertyTag_RemovesAttributeAndPreservesOtherAttributes, RemoveFixedTypeTag_PreservesDocumentationAndOtherAttributes, CourseProjectorMembers, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagCrossProjectGuardTests.cs` | CrossProjectDiagnostic_WithIncompleteProperties_OffersNoFix, implementationSource, ApplyActionAsync, CrossProjectDiagnostic_WhenTagIsMissingInContract_OffersNoFix, contractSource, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedCommandQueryEventTagGuardTests.cs` | RemoveEventTagAsync_WhenAttributeCannotBeRemoved_ReturnsSameDocument |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedEventTypeCodeFixTests.cs` | RemainingDiagnostics, Text |

## Connected Communities

- **Filin.Abstractions · CreateDiagnosticAsync** (5 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (5 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-238")
explore(operation:"context", task:"understand Filin.Abstractions · QueryTagTestHelper", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
