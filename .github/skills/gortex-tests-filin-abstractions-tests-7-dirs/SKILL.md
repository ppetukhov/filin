---
name: gortex-tests-filin-abstractions-tests-7-dirs
description: "Work in the tests/Filin.Abstractions.Tests +7 dirs area — 126 symbols across 9 files (80% cohesion)"
---

# tests/Filin.Abstractions.Tests +7 dirs

126 symbols | 9 files | 80% cohesion

## When to Use

Use this skill when working on files in:
- `eng/Release.Automation/src/AnalyzerReleasesManager.cs`
- `src/Common/Text/ValueStringBuilder.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/GeneratorTestHelper.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs`
- `src/Filin.EventStore.Postgres/tests/ValueStringBuilderTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `eng/Release.Automation/src/AnalyzerReleasesManager.cs` | GetRelatedProjectDirectories, project |
| `src/Common/Text/ValueStringBuilder.cs` | initialBuffer, Append, s, _pos, Append, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs` | attribute, UpdateAttribute, version, constructor |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | T, queries, token, GenerateClassHeirerarhyInner, GenerateClassHeirerarhyCore, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs` | ProjectionId_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GeneratorTestHelper.cs` | result, FormatSources |
| `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs` | position, ReadCommandTextCache, AppendComma, CreateAppendEventsCommandSlow, afterPosition, ... |
| `src/Filin.EventStore.Postgres/tests/ValueStringBuilderTests.cs` | Append_MultipleGrows_WorksConsistently, Append_String_Null_DoesNothing, Dispose_ClearsBuilderAndReturnsPoolArray, Length_Set_ExceedingCapacity_ThrowsInDebug, Append_EmptyString_DoesNotAlterState, ... |

## Connected Communities

- **src/Internal +11 dirs** (8 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (4 cross-edges)
- **gen/Filin.Generators · Add** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-254")
explore(operation:"context", task:"understand tests/Filin.Abstractions.Tests +7 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
