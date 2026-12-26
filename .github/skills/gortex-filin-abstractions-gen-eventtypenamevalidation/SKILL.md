---
name: gortex-filin-abstractions-gen-eventtypenamevalidation
description: "Work in the Filin.Abstractions/gen · EventTypeNameValidation area — 96 symbols across 9 files (69% cohesion)"
---

# Filin.Abstractions/gen · EventTypeNameValidation

96 symbols | 9 files | 69% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesFixAllProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeNameValidation.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/ProjectorNameValidation.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/UnusedEventTypeAnalyzer.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidEventTypeNameCodeFixProvider.cs` | version, cancellationToken, targetExpression, context, eventTypeAttribute, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/InvalidProjectorNameCodeFixProvider.cs` | document, cancellationToken, replacement, context, ReplaceNameAsync, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/Localization.cs` | GetReplaceQueryEventTypeTitle, eventTypeName |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/QueryEventTypesFixAllProvider.cs` | cancellationToken, GetDocuments, GetFixAsync, context, semanticModel, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeAttributeSyntax.cs` | constructor, HasVersionParameter |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs` | eventTypeAttribute, declarations, VisitType, type, canonicalNames |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeNameValidation.cs` | HasVersionSuffix, IsValidName, name, character, version, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/ProjectorNameValidation.cs` | name, IsValidProjectorName, SanitizeProjectorName, versionSpecified, name, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/UnusedEventTypeAnalyzer.cs` | catalog, context, AnalyzeAttribute, eventTypeAttribute |

## Connected Communities

- **Filin.Abstractions · CodeFixTestHelper** (7 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (4 cross-edges)
- **Filin.Abstractions · GetString** (2 cross-edges)
- **gen/Filin.Generators · Add** (2 cross-edges)
- **Filin.Abstractions · FindSimilar** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-137")
explore(operation:"context", task:"understand Filin.Abstractions/gen · EventTypeNameValidation", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
