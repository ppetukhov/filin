---
name: gortex-filin-abstractions-applyfixasync-duplicateeventtypecodefixprovider
description: "Work in the Filin.Abstractions · ApplyFixAsync · DuplicateEventTypeCodeFixProvider area — 175 symbols across 14 files (83% cohesion)"
---

# Filin.Abstractions · ApplyFixAsync · DuplicateEventTypeCodeFixProvider

175 symbols | 14 files | 83% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeFixAllProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixProvider.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DeciderAttributeCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/FixAllGuardTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidProjectorNameCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagTestHelper.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedEventTypeCodeFixTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs` | document, newRoot, FindAttribute, TryApplyVersion, cancellationToken, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeFixAllProvider.cs` | solution, GetFixAsync, fixAllContext, GetSupportedFixAllScopes, context, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesCodeFixProvider.cs` | FixableDiagnosticIds, ReplaceQueryEventTypeEquivalenceKeyPrefix, GetFixAllProvider, QueryEventTypesCodeFixProvider, RemoveQueryEventTypeEquivalenceKey |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DeciderAttributeCodeFixTests.cs` | project, project, cancellationToken, GetAllDiagnosticsAsync, DocumentDiagnosticProvider, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixGuardTests.cs` | FixAllProvider_GetFixAsync_NoDiagnostics_ReturnsNull, GetDocumentDiagnosticsAsync, document, cancellationToken, CreateFixAllContext, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DuplicateEventTypeCodeFixTests.cs` | cancellationToken, project, project, cancellationToken, GetDocumentDiagnosticsAsync, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/FixAllGuardTests.cs` | cancellationToken, document, project, cancellationToken, GetDocumentDiagnosticsAsync, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidEventTypeNameCodeFixTests.cs` | GetProjectDiagnosticsAsync, cancellationToken, cancellationToken, GetDocumentDiagnosticsAsync, cancellationToken, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/InvalidProjectorNameCodeFixTests.cs` | GetProjectDiagnosticsAsync, project, GetAllDiagnosticsAsync, cancellationToken, cancellationToken, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/MissingPartialModifierCodeFixTests.cs` | cancellationToken, cancellationToken, project, GetProjectDiagnosticsAsync, GetAllDiagnosticsAsync, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/ProjectorIdCodeFixTests.cs` | GetProjectDiagnosticsAsync, GetAllDiagnosticsAsync, project, GetDocumentDiagnosticsAsync, cancellationToken, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryEventTypesCodeFixTests.cs` | cancellationToken, Typo_OffersSimilarDeclaredNameWithVersion, cancellationToken, actionSelector, RemoveLastValue_RemovesAttributeAndPreservesDocumentationAndOtherAttributes, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/QueryTagTestHelper.cs` | GetDocumentDiagnosticsAsync, GetProjectDiagnosticsAsync, GetAllDiagnosticsAsync, project, project, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/UnusedEventTypeCodeFixTests.cs` | project, GetAllDiagnosticsAsync, project, cancellationToken, cancellationToken, ... |

## Connected Communities

- **tests/Filin.Abstractions.Tests +8 dirs** (5 cross-edges)
- **Filin.Abstractions · CodeFixTestHelper** (2 cross-edges)
- **Filin.Abstractions · EventTypeDuplicateCatalog_Handl…** (1 cross-edges)
- **Filin.Abstractions/gen · EventTypeNameValidation** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-231")
explore(operation:"context", task:"understand Filin.Abstractions · ApplyFixAsync · DuplicateEventTypeCodeFixProvider", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
