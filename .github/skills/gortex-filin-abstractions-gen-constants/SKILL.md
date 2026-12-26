---
name: gortex-filin-abstractions-gen-constants
description: "Work in the Filin.Abstractions/gen · Constants area — 152 symbols across 15 files (76% cohesion)"
---

# Filin.Abstractions/gen · Constants

152 symbols | 15 files | 76% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DeciderEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.ProjectorIdEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Constants.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/InvalidTagNameAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/MissingProjectorQueryEventTypesAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/MissingQueryEventTypesAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/UnusedCommandQueryEventTagAnalyzer.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/UnusedCommandQueryEventTagCodeFixProvider.cs` | ReplaceEventTagAsync, document, targetExpression, context, RegisterCodeFixesAsync, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs` | _generatedExtensionsClassNameSyntax, targetType, hasEventTags, CreateToDcbEvent_IWithQueryTags, targetType, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DeciderEmitter.cs` | _namespaceMetadata |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | MethodAccessibility, QueryTypeSyntax, TagTypeSyntax, IWithQueryTagsTypeSyntax, ImmutableArrayQueryItemTypeSyntax, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs` | eventTags, CreateGetEventTagMethod, targetType, tag, TagByMemberToStringExpression, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs` | _namespaceMetadata, fieldName, _eventTypesGeneratedExtensionsClassNameSyntax, GetEventTypeMethod, _metadataEmitter, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.ProjectorIdEmitter.cs` | _namespaceMetadata |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs` | QueriesGeneratedSyntax, CreateGetProjectionIdMethod, projectorIdIdentifier, GetProjectionIdWithTagParamsMethod, GetQueryMethod, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Constants.cs` | EventTypeAttribute, EventTypeTypeFullName, ToDcbEventMethod, IProjectorFullName, TagsFullName, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/InvalidTagNameAnalyzer.cs` | Initialize, context |
| `src/Filin.Abstractions/gen/Filin.Generators/MissingProjectorQueryEventTypesAnalyzer.cs` | Initialize, context |
| `src/Filin.Abstractions/gen/Filin.Generators/MissingQueryEventTypesAnalyzer.cs` | context, Initialize |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagParametersAnalyzer.cs` | Initialize, context |
| `src/Filin.Abstractions/gen/Filin.Generators/QueryTagsAnalyzer.cs` | Initialize, context |
| `src/Filin.Abstractions/gen/Filin.Generators/UnusedCommandQueryEventTagAnalyzer.cs` | context, Initialize |

## Entry Points

- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs::QueryEmitter.CreateProjectionIdCore`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs::QueryEmitter.CreateQueryCoreMethod`

## Connected Communities

- **Filin.Abstractions · CodeFixTestHelper** (3 cross-edges)
- **gen/Filin.Generators · Add** (2 cross-edges)
- **Filin.Abstractions · CommandQueryEventTagAnalysis** (2 cross-edges)
- **Filin.Abstractions · CollectedSourceTags_HandleAttri…** (1 cross-edges)
- **Filin.Abstractions · AnalyzeType** (1 cross-edges)
- **Filin.Abstractions · GetString** (1 cross-edges)
- **gen/Filin.Generators · AnalyzeAttribute** (1 cross-edges)
- **gen/Filin.Generators · AnalyzeSymbol · MissingProjectorQueryEventTypesAnalyzer** (1 cross-edges)
- **Filin.Abstractions · QueryEventTypeSelection_Resolve…** (1 cross-edges)
- **gen/Filin.CodeFixes · TryRemoveAttributeFromRoot** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-141")
explore(operation:"context", task:"understand Filin.Abstractions/gen · Constants", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs::QueryEmitter.CreateProjectionIdCore"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
