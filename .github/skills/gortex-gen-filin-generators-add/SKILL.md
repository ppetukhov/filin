---
name: gortex-gen-filin-generators-add
description: "Work in the gen/Filin.Generators · Add area — 289 symbols across 24 files (82% cohesion)"
---

# gen/Filin.Generators · Add

289 symbols | 24 files | 82% cohesion

## When to Use

Use this skill when working on files in:
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypeNameComparer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.MissingPartialReporter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.TagTargetsParser.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryReferenceIndex.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDuplicateCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/EventTypeUsageCatalog.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/PartialTypeHelper.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpec.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpecComparer.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/SymbolFlag.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeRef.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpec.cs`
- `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpecComparer.cs`

## Key Files

| File | Symbols |
|------|---------|
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.DcbEventEmitter.cs` | eventTypes, eventTags, Emit, tagTargets, ctx, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.Emitter.cs` | input, SanitizeIdentifierName |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsEmitter.cs` | CreateGetEventTagMethod, eventTags, tuples, tagTargets, targetType, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTagsParser.cs` | EventTagComparer, token, GetHashCode, HashCode, Equals, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypeNameComparer.cs` | x, EventTypeNameComparer, y, Equals, GetHashCode, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesEmitter.cs` | eventTypes, EmitEventTypes, ctx |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.EventTypesParser.cs` | ParseEventTypes, y, GetHashCode, x, Instance, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.MissingPartialReporter.cs` | tagTargets, queries, HasAttribute, Entry, hasQuery, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryEmitter.cs` | queryItems, tagParameters, queryItems, CreateQueryItemsArrayField, CreateQueryTagParamsField, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.QueryParser.cs` | GetHashCode, ObjectSpecEqualityComparer, Instance, T2, Equals, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.TagTargetsParser.cs` | token, TargetType, HasInheritedGetTagsMethod, ShouldReportMissingPartial, Normalize, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs` | TagParameters, TargetType, TargetType, context, input, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryEventTagAnalysis.cs` | queryTagParametersAttribute, VisitType, tagsByState, type, isSource, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/CommandQueryReferenceIndex.cs` | CommandQueryReferenceIndex.<init>, HasUserGetTagsMethod, UsesAbstractions, Tags, queryInterface, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeCatalog.cs` | Contains, canonicalName |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeDuplicateCatalog.cs` | typesByCanonicalName, counts, eventTypeAttribute, type, versionsByBaseName, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/EventTypeUsageCatalog.cs` | Contains, canonicalName |
| `src/Filin.Abstractions/gen/Filin.Generators/PartialTypeHelper.cs` | IsPartial, token, token, IsPartialChain, type, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpec.cs` | ObjectSpec, DisplayParts, Type |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/ObjectSpecComparer.cs` | obj, y, x, x, GetHashCode, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/SymbolFlag.cs` | Ok, IsStatic, IsImplicitlyDeclared, SymbolFlag, IsAbstract |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeRef.cs` | GetHashCode |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpec.cs` | IdentifierCompatibleSubstring, Flags, GetFlag, FullName, TypeSymbol, ... |
| `src/Filin.Abstractions/gen/Filin.Generators/Specs/TypeSpecComparer.cs` | obj, GetHashCode, y, Equals, x, ... |

## Entry Points

- `src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs::CodeGenerator.Initialize`

## Connected Communities

- **Filin.Abstractions/gen · Constants** (7 cross-edges)
- **Filin.Abstractions/gen · EventTypeNameValidation** (3 cross-edges)
- **tests/Filin.Abstractions.Tests +8 dirs** (2 cross-edges)
- **tests/Filin.Generators.Tests +14 dirs** (1 cross-edges)
- **gen/Filin.Generators · Convert** (1 cross-edges)
- **Filin.Abstractions · CommandQueryEventTagAnalysis** (1 cross-edges)
- **gen/Filin.Generators · Decider** (1 cross-edges)
- **gen/Filin.Generators · ConvertCore** (1 cross-edges)
- **Filin.Abstractions · CodeFixTestHelper** (1 cross-edges)
- **gen/Filin.Generators · CollectSourceTags** (1 cross-edges)

## How to Explore

```
analyze(operation:"communities", id:"community-142")
explore(operation:"context", task:"understand gen/Filin.Generators · Add", format:"gcx")
relations(operation:"usages", target:{symbol:"src/Filin.Abstractions/gen/Filin.Generators/CodeGenerator.cs::CodeGenerator.Initialize"}, format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
