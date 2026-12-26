---
name: gortex-tests-filin-abstractions-tests-8-dirs
description: "Work in the tests/Filin.Abstractions.Tests +8 dirs area — 137 symbols across 11 files (81% cohesion)"
---

# tests/Filin.Abstractions.Tests +8 dirs

137 symbols | 11 files | 81% cohesion

## When to Use

Use this skill when working on files in:
- `eng/Release.Automation/src/AnalyzerReleasesManager.cs`
- `src/Common/Text/ValueStringBuilder.cs`
- `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/src/EventType.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/GeneratorTestHelper.cs`
- `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs`
- `src/Filin.EventStore.Postgres/tests/ValueStringBuilderTests.cs`

## Key Files

| File | Symbols |
|------|---------|
| `eng/Release.Automation/src/AnalyzerReleasesManager.cs` | GetRelatedProjectDirectories, project |
| `src/Common/Text/ValueStringBuilder.cs` | ValueStringBuilder, _pos, value, AsSpan, initialBuffer, ... |
| `src/Filin.Abstractions/gen/Filin.CodeFixes/DuplicateEventTypeCodeFixProvider.cs` | constructor, attribute, UpdateAttribute, version |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | membersFactory, token, T, queries, queries, ... |
| `src/Filin.Abstractions/src/EventType.cs` | provider, charsWritten, destination, AsSpan, format, ... |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventPositionTests.cs` | EventPosition_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/EventTypeTests.cs` | name, EventType_Constructor_From_String, expectedHash, expectedIsDefault, EventType_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/ProjectionIdTests.cs` | ProjectionId_IUtf8SpanFormattable_TryFormat |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GeneratorTestHelper.cs` | FormatSources, result |
| `src/Filin.EventStore.Postgres/src/Internal/PgCommandFactory.cs` | GetPlaceHolder, query, appendCondition, CreateAppendCommandText, CreateAppendEventCommand, ... |
| `src/Filin.EventStore.Postgres/tests/ValueStringBuilderTests.cs` | Append_Span_AddsContentCorrectly, Length_Set_ExceedingCapacity_ThrowsInDebug, UseAfterDispose_SafeDefaultBehavior, ValueStringBuilderTests, Append_String_Null_DoesNothing, ... |

## Connected Communities

- **src/Internal +11 dirs** (8 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (4 cross-edges)
- **gen/Filin.Generators · Add** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-252")
explore(operation:"context", task:"understand tests/Filin.Abstractions.Tests +8 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
