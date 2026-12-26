---
name: gortex-tests-filin-generators-tests-9-dirs
description: "Work in the tests/Filin.Generators.Tests +9 dirs area — 162 symbols across 31 files (72% cohesion)"
---

# tests/Filin.Generators.Tests +9 dirs

162 symbols | 31 files | 72% cohesion

## When to Use

Use this skill when working on files in:
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllOrders.cs`
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllProducts.cs`
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetOrder.cs`
- `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetProduct.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllBooks.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllCopies.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllMembers.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetBook.cs`
- `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetMember.cs`
- `playground/OptInToken/OptInToken.Contract/UseCases/GetAllOptIns.cs`
- `playground/OptInToken/OptInToken.Contract/UseCases/GetOptIn.cs`
- `samples/QuickStart/QuickStart.Domain/UseCases.cs`
- `src/Filin.Abstractions/src/DcbEvent.cs`
- `src/Filin.Abstractions/src/DecideResult.cs`
- `src/Filin.Abstractions/src/DecideResultEnumerator.cs`
- `src/Filin.Abstractions/src/IQuery.cs`
- `src/Filin.Abstractions/src/IWithQueryTags.cs`
- `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DecideResultTests.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithEventTagAndManualGetTags_SkipsTagExtensions.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithManualGetTagsAndNoEventTag_GeneratesMergedTags.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithoutTags_GeneratesTagsPassthrough.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_DuplicateEventTypeName_UsesSingleGeneratedField.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_SpacesAtAndVersionSuffix_PreservesNamesAndSkipsInvalidSuffix.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_VersionsAndNestedTypes_GeneratesEventTypesAndManifest.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_WhitespaceAndSpecialCharacters_PreservesInternalWhitespaceAndSkipsInvalidNames.verified.cs`
- `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs`
- `src/Filin.EventStore.Postgres/tests/AppendEventsBlockTests.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestContext.cs`
- `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestDbCommandFactory.cs`
- `src/Filin/tests/TestSupport.cs`

## Key Files

| File | Symbols |
|------|---------|
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllOrders.cs` | GetAllOrders |
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetAllProducts.cs` | GetAllProducts |
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetOrder.cs` | OrderId, GetOrder |
| `playground/DynamicProductPrice/DynamicProductPrice.Contract/UseCases/GetProduct.cs` | ProductId, GetProduct |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllBooks.cs` | GetAllBooks |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllCopies.cs` | GetAllCopies |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetAllMembers.cs` | GetAllMembers |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetBook.cs` | BookId, GetBook |
| `playground/LibraryLoans/LibraryLoans.Contract/UseCases/GetMember.cs` | MemberId, GetMember |
| `playground/OptInToken/OptInToken.Contract/UseCases/GetAllOptIns.cs` | GetAllOptIns |
| `playground/OptInToken/OptInToken.Contract/UseCases/GetOptIn.cs` | Otp, GetOptIn, EmailAddress |
| `samples/QuickStart/QuickStart.Domain/UseCases.cs` | GetActiveCourses |
| `src/Filin.Abstractions/src/DcbEvent.cs` | EventType, Tags, Payload, DcbEvent |
| `src/Filin.Abstractions/src/DecideResult.cs` | @event, Success, @event, events, events, ... |
| `src/Filin.Abstractions/src/DecideResultEnumerator.cs` | DecideResultEnumerator.<init>, values |
| `src/Filin.Abstractions/src/IQuery.cs` | TProjection, IQuery |
| `src/Filin.Abstractions/src/IWithQueryTags.cs` | IWithQueryTags |
| `src/Filin.Abstractions/tests/Filin.Abstractions.Tests/DecideResultTests.cs` | SubmissionEntry_Constructor_Throw_ArgumentNullExecption, SubmissionEntry_Constructor_One_DcbEvent, SubmissionEntry_Constructor_Some_DcbEvents, DecideResultTests |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithEventTagAndManualGetTags_SkipsTagExtensions.verified.cs` | ToDcbEvent, EventTypeToDcbEventExtensions, ToDcbEvent, evt, command, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithManualGetTagsAndNoEventTag_GeneratesMergedTags.verified.cs` | command, ToDcbEvent, tags, evt, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithTagsAndCommand_GeneratesToDcbEventOverloads.verified.cs` | command, evt, evt, tags, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/DcbEventGeneratorTests.DcbEvent_EventWithoutTags_GeneratesTagsPassthrough.verified.cs` | evt, ToDcbEvent, command, ToDcbEvent, tags, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_DuplicateEventTypeName_UsesSingleGeneratedField.verified.cs` | evt, ToDcbEvent, tags, ToDcbEvent, command, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_SpacesAtAndVersionSuffix_PreservesNamesAndSkipsInvalidSuffix.verified.cs` | evt, command, evt, ToDcbEvent, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_VersionsAndNestedTypes_GeneratesEventTypesAndManifest.verified.cs` | ToDcbEvent, command, evt, tags, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/EventTypeGeneratorTests.EventType_WhitespaceAndSpecialCharacters_PreservesInternalWhitespaceAndSkipsInvalidNames.verified.cs` | ToDcbEvent, evt, evt, ToDcbEvent, ToDcbEvent, ... |
| `src/Filin.Abstractions/tests/Filin.Generators.Tests/GenerationOptionsGeneratorTests.GenerationOptions_CustomNames_UsesConfiguredRootNamespaceAndClassNames.verified.cs` | CustomEventTypeExtensions, evt, tags, ToDcbEvent, ToDcbEvent, ... |
| `src/Filin.EventStore.Postgres/tests/AppendEventsBlockTests.cs` | AppendEventsBlockTests, _block, Dispose, AppendEvent_WhenSuccess_ReturnsSequencedEventResult, ExecuteAsync_WhenOperationCanceled_SetsCanceledOnContext, ... |
| `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestContext.cs` | AppendBlockTestContext, Tcs, IsCanceled, Exception, CancellationToken |
| `src/Filin.EventStore.Postgres/tests/Internal/AppendBlockTestDbCommandFactory.cs` | events, appendCondition, CreateAppendEventsCommand |
| `src/Filin/tests/TestSupport.cs` | Requests, _requests |

## How to Explore

```
analyze(operation:"communities", id:"community-249")
explore(operation:"context", task:"understand tests/Filin.Generators.Tests +9 dirs", format:"gcx")
```

_`format: "gcx"` returns the [GCX1 compact wire format](../../docs/wire-format.md) — round-trippable, ~27% fewer tokens than JSON. Drop it for JSON output; agents using `@gortex/wire` or the Go `github.com/gortexhq/gcx-go` package decode either._
