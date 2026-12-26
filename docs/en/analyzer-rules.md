# Analyzer Rules

[English](analyzer-rules.md) | [Русский](../ru/analyzer-rules.md)

Filin ships Roslyn analyzers for source generation, type contracts, event types, query selection, and event tags. Each rule has a stable ID, a standard Roslyn category, and `Warning` severity. Diagnostics and their descriptions are localized for English and Russian IDE locales.

## Rule overview

| ID | Title | Topic | Category | Code fix |
| --- | --- | --- | --- | --- |
| [FILIN101](#filin101) | Generated members require partial types | Generation | `Usage` | Add `partial` |
| [FILIN201](#filin201) | IDecider is missing `[Decider]` | Type contracts | `Usage` | Add `[Decider]` |
| [FILIN202](#filin202) | `[Decider]` requires an `IDecider` implementation | Type contracts | `Usage` | Implement `IDecider` or remove the attribute |
| [FILIN203](#filin203) | IProjector is missing `[ProjectorId]` | Type contracts | `Usage` | Add `[ProjectorId]` |
| [FILIN204](#filin204) | `[ProjectorId]` requires an `IProjector` implementation | Type contracts | `Usage` | Implement `IProjector` or remove the attribute |
| [FILIN205](#filin205) | Invalid projector name | Type contracts | `Naming` | Remove or replace the name |
| [FILIN301](#filin301) | Unknown event type in `[QueryEventTypes]` | Event types | `Design` | Remove or replace the value |
| [FILIN302](#filin302) | Invalid event type name | Event types | `Naming` | Remove or replace the name |
| [FILIN303](#filin303) | Event type is never selected | Event types | `Design` | Remove `[EventType]` |
| [FILIN304](#filin304) | Duplicate event type name and version | Event types | `Design` | Increase the version |
| [FILIN401](#filin401) | `[QueryTagParameters]` matches no event tag | Queries | `Design` | Remove the parameter |
| [FILIN402](#filin402) | `[QueryTags]` matches no event tag | Queries | `Design` | Remove the tag |
| [FILIN403](#filin403) | `[QueryEventTypes]` is missing for query id | Queries | `Usage` | Add, change the query id, or remove |
| [FILIN404](#filin404) | Projector is missing `[QueryEventTypes]` | Queries | `Usage` | Add `[QueryEventTypes]` |
| [FILIN501](#filin501) | `[EventTag]` is ignored by the projector | Tags | `Design` | Remove or replace the tag |
| [FILIN502](#filin502) | Invalid tag name | Tags | `Naming` | Remove or replace the tag |

## Rule IDs and categories

Rule IDs are grouped by topic, and the first digit after `FILIN` selects the block:

- `1xx` — source generation and partial types;
- `2xx` — decider and projector type contracts;
- `3xx` — event types;
- `4xx` — query selection and query tags;
- `5xx` — command, query, and projector event tags;
- `6xx`–`9xx` — reserved for future topics.

New rules take the next free number in their block; `FILINx00` is never used and removed numbers are not reused. The block is a navigation and allocation aid only. The Roslyn category is chosen independently by the meaning of the rule: domain design errors use `Design`, generation mechanics use `Usage`, and identifier naming constraints use `Naming`.

Configure a rule by ID:

```ini
[*.cs]
dotnet_diagnostic.FILIN301.severity = error
```

Or configure a whole standard category:

```ini
[*.cs]
dotnet_analyzer_diagnostic.category-Design.severity = warning
dotnet_analyzer_diagnostic.category-Naming.severity = suggestion
```

## FILIN101

**Title:** Generated members require partial types

**Category:** `Usage`

**Severity:** `Warning`

### Cause

The source generator needs to add members to a type or its containing types, but one of them is not declared `partial`. This applies when a type:

- implements `Filin.IWithQueryTags` or a derived interface such as `ICommand<TState>` and has no `GetTags()` implementation;
- uses `[QueryEventTypes]`, `[QueryTags]`, or `[QueryTagParameters]` with values that produce generated query members;
- implements `IProjector` and uses `[ProjectorId]` with a non-empty projector name.

### How to fix

Mark the type and its containing types as `partial`, or provide the generated members manually where applicable. The code fix adds `partial` to the type and all non-partial containing types.

Incorrect:

```csharp
public sealed class CreateCourse : ICommand<ActiveCourses>;
```

Correct:

```csharp
public sealed partial class CreateCourse : ICommand<ActiveCourses>;
```

## FILIN201

**Title:** IDecider is missing [Decider]

**Category:** `Usage`

**Severity:** `Warning`

### Cause

A class or struct implements `Filin.IDecider<TCommand, TState>` but is not marked with `Filin.DeciderAttribute`. The source generator discovers deciders only through this attribute, so the implementation would otherwise be ignored.

### How to fix

Add `[Decider]` to the decider type. The code fix adds the attribute and keeps existing attributes and documentation.

Incorrect:

```csharp
public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
{
}
```

Correct:

```csharp
[Decider]
public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
{
}
```

## FILIN202

**Title:** [Decider] requires an IDecider implementation

**Category:** `Usage`

**Severity:** `Warning`

### Cause

A class or struct is marked with `[Decider]` but does not implement `Filin.IDecider<TCommand, TState>`. Declaring the attribute without implementing the interface creates a misleading decider declaration.

### How to fix

Remove `[Decider]` from the type if it is not a decider, or implement `IDecider<TCommand, TState>` with the required static `Decide` methods. The code fix can remove the attribute or, when a valid static `Decide` method determines the types, add the interface: a two-parameter `Decide(command, state)` fixes the exact pair, and a single-parameter `Decide(command)` infers the state from the command's `ICommand<TState>` implementation.

Incorrect:

```csharp
[Decider]
public sealed class CreateCourseDecider;
```

Correct:

```csharp
[Decider]
public sealed class CreateCourseDecider : IDecider<CreateCourse, ActiveCourses>
{
    public static DecideResult Decide(CreateCourse command) => ...;

    public static DecideResult Decide(CreateCourse command, ActiveCourses state) => ...;
}
```

## FILIN203

**Title:** IProjector is missing [ProjectorId]

**Category:** `Usage`

**Severity:** `Warning`

### Cause

A class or struct implements `Filin.IProjector<TState>` but is not marked with `Filin.ProjectorIdAttribute`. The source generator discovers projectors through this attribute, so the implementation would otherwise not receive its generated `ProjectorId`.

### How to fix

Add `[ProjectorId("...")]` to the projector type, replacing the placeholder with a unique projector name. The code fix adds the attribute and derives the default name from the type name by trimming a trailing `Projector` and then a trailing `State`, for example `CreateCourseProjector` becomes `[ProjectorId("CreateCourse")]`. Existing attributes and documentation are preserved.

Incorrect:

```csharp
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>
{
}
```

Correct:

```csharp
[ProjectorId("CreateCourse")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>
{
}
```

## FILIN204

**Title:** [ProjectorId] requires an IProjector implementation

**Category:** `Usage`

**Severity:** `Warning`

### Cause

A class or struct is marked with `[ProjectorId]` but does not implement `Filin.IProjector<TState>`. Declaring the attribute without implementing the interface creates a misleading projector declaration.

### How to fix

Remove `[ProjectorId]` from the type if it is not a projector, or implement `IProjector<TState>` with the required static projection methods. The code fix can remove the attribute or, when a valid static `Project` method determines the state type, add the interface: a single-parameter `Project(DcbEventSequenced)` infers the state from its return type, and a two-parameter `Project(DcbEventSequenced, TState)` requires the state parameter and return type to match.

Incorrect:

```csharp
[ProjectorId("CreateCourse")]
public sealed class CreateCourseProjector;
```

Correct:

```csharp
[ProjectorId("CreateCourse")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>
{
    public static CreateCourseState Project(DcbEventSequenced domainEvent) => ...;

    public static CreateCourseState Project(DcbEventSequenced domainEvent, CreateCourseState state) => ...;
}
```

## FILIN205

**Title:** Invalid projector name

**Category:** `Naming`

**Severity:** `Warning`

### Cause

A projector name in `[ProjectorId]` is `null`, empty, or contains only whitespace; starts or ends with a whitespace character; contains a control character (`\t`, `\r`, `\n`, and similar); contains an invisible Unicode formatting character such as a zero-width space; or contains a line or paragraph separator (`U+2028`, `U+2029`). Printable Unicode space separators (category `Zs`, for example a regular space or NBSP) are allowed only inside a name, between non-whitespace characters. The `@` character is allowed inside a name, except that a name ending with `@` followed by digits (for example `"CreateCourse@1"`) is invalid when the attribute version argument is omitted, because it duplicates the `Name@Version` canonical form.

### How to fix

Remove invalid characters from the name and trim leading and trailing whitespace. The code fix can replace an invalid name with the sanitized name, remove the `[ProjectorId]` attribute when no valid name remains, or, when a name ends with `@<digits>` and no version argument is specified, move the version into the `[ProjectorId]` version argument.

Incorrect:

```csharp
[ProjectorId("   ")]
public sealed partial class EmptyProjector : IProjector<EmptyState>;

[ProjectorId(" CreateCourse ")]
public sealed partial class PaddedProjector : IProjector<CreateCourseState>;

[ProjectorId("CreateCourse@1")]
public sealed partial class VersionedProjector : IProjector<CreateCourseState>;
```

Correct:

```csharp
[ProjectorId("Create Course")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;

[ProjectorId("CreateCourse", 1)]
public sealed partial class CreateCourseV1Projector : IProjector<CreateCourseState>;

[ProjectorId("Course@Created")]
public sealed partial class CourseAtCreatedProjector : IProjector<CreateCourseState>;
```

## FILIN301

**Title:** Unknown event type in [QueryEventTypes]

**Category:** `Design`

**Severity:** `Warning`

### Cause

A `[QueryEventTypes]` entry does not match any event type declared with `[EventType]` in the current compilation or its references. Event type names are matched exactly, including their version. A version `0` event uses its name without a suffix, while a non-zero version uses the `Name@Version` form.

### How to fix

Use a declared canonical event type name, or remove the invalid value from `[QueryEventTypes]`. The code fix can remove the value (removing the whole attribute when no event types remain), replace it with an existing version of the same event name, or replace it with a similar declared event type name.

Incorrect:

```csharp
[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseRenamed")]
public sealed partial class CourseProjector : IProjector<CourseState>;
```

Correct:

```csharp
[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseRenamed@1")]
public sealed partial class CourseProjector : IProjector<CourseState>;
```

## FILIN302

**Title:** Invalid event type name

**Category:** `Naming`

**Severity:** `Warning`

### Cause

An event type name in `[EventType]` or `[QueryEventTypes]` is empty, `null`, or contains only whitespace; starts or ends with a whitespace character; contains a control character (`\t`, `\r`, `\n`, and similar); contains an invisible Unicode formatting character such as a zero-width space; or contains a line or paragraph separator (`U+2028`, `U+2029`). Printable Unicode space separators (category `Zs`, for example a regular space or NBSP) are allowed only inside a name, between non-whitespace characters. The `@` character is also allowed, except that an `[EventType]` name ending with `@` followed by digits (for example `"CourseCreated@1"`) is invalid when the attribute version argument is omitted, because it duplicates the `Name@Version` canonical form.

### How to fix

Remove invalid characters from the name and trim leading and trailing whitespace, and provide a declared event type name for `[QueryEventTypes]`. The code fix can replace an invalid value with an existing declared event name after removing invalid characters and trimming whitespace, or remove the value (and the whole attribute when no values remain). For `[EventType]`, the code fix can replace the name after removing invalid characters and trimming whitespace, or remove the `[EventType]` attribute when no valid name remains. When an `[EventType]` name ends with `@<digits>` and no version argument is specified, the "Move version to the [EventType] argument" code fix rewrites `[EventType("CourseCreated@1")]` as `[EventType("CourseCreated", 1)]`.

Incorrect:

```csharp
[EventType("   ")]
public sealed class EmptyName;

[EventType(" CourseCreated ")]
public sealed class PaddedName;

[EventType("Course Created@1")]
public sealed class CourseCreated;
```

Correct:

```csharp
[EventType("Course Created")]
public sealed class CourseCreated;

[EventType("Course Created", 1)]
public sealed class CourseCreatedV1;

[EventType("Course@Created")]
public sealed class CourseAtCreated;

[QueryEventTypes("Course Created", "Course Created@1")]
public sealed partial class CourseProjector : IProjector<CourseState>;
```

## FILIN303

**Title:** Event type is never selected

**Category:** `Design`

**Severity:** `Warning`

### Cause

An event type declared with `[EventType]` is not referenced by any `[QueryEventTypes]` attribute in the current compilation or its referenced assemblies. Event type names are matched exactly, including their version: a version `0` event is referenced by `Name`, while a non-zero version is referenced by `Name@Version`. A reference to `Name` does not use `Name@1`, and vice versa.

### How to fix

Reference the event type's canonical name in a query's `[QueryEventTypes]` attribute, or remove the unused `[EventType]` attribute. The code fix removes the `[EventType]` attribute while preserving the type declaration, other attributes, comments, and documentation.

Incorrect:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated;

[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseCreated")]
public sealed class Projector;
```

Correct:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated;

[EventType("CourseRenamed", 1)]
public sealed class CourseRenamedV1;

[QueryEventTypes("CourseCreated", "CourseRenamed@1")]
public sealed class Projector;
```

## FILIN304

**Title:** Duplicate event type name and version

**Category:** `Design`

**Severity:** `Warning`

### Cause

An `[EventType]` declaration uses a canonical event type name that is also declared by another type in the current compilation or a referenced assembly. Names are compared exactly, including their version: `Name` and `Name@0` are the same event type, while `Name` and `Name@1` are different versions. Invalid names handled by FILIN302 are ignored.

### How to fix

Increase the version of one declaration so each event type has a unique name and version. The code fix sets the version to the next unused version for the same base name, adds a missing version argument, and preserves the existing argument style, comments, and formatting. Fix All assigns distinct versions to all fixed duplicate declarations. Query references may need to be updated to the new canonical name.

Incorrect:

```csharp
[EventType("CourseCreated")]
public sealed class FirstCourseCreated;

[EventType("CourseCreated")]
public sealed class SecondCourseCreated;
```

Correct:

```csharp
[EventType("CourseCreated")]
public sealed class FirstCourseCreated;

[EventType("CourseCreated", 1)]
public sealed class SecondCourseCreated;
```

## FILIN401

**Title:** [QueryTagParameters] matches no event tag

**Category:** `Design`

**Severity:** `Warning`

### Cause

A `[QueryTagParameters]` value does not match any tag that an event type selected by `[QueryEventTypes]` with the same query identifier can produce. Query tag parameters are matched as tag prefixes: `course` matches tags starting with `course:`. A fixed `[EventTag]` on an event type matches when its value starts with that prefix, while an `[EventTag]` on a property or record parameter produces `tag:value` tags. The `From` property is the source prefix for an incoming tag and is not checked against event tags. Queries whose selected event types use hand-written `GetTags()` implementations or contain unresolved event type names are not reported. Queries without a matching `[QueryEventTypes]` attribute, or with an empty `[QueryEventTypes]` event list that allows any event type, are also not reported.

### How to fix

Remove the unmatched value from `[QueryTagParameters]`, or add a matching `[EventTag]` to one of the selected event types. The code fix removes only the unmatched value and removes the whole attribute when no values remain. Fix All supports document, project, and solution scopes.

Incorrect:

```csharp
[EventType("CourseRenamed")]
public sealed class CourseRenamed([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseRenamed")]
[QueryTagParameters("student")]
public sealed class Projector;
```

Correct:

```csharp
[EventType("CourseRenamed")]
public sealed class CourseRenamed([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseRenamed")]
[QueryTagParameters("course")]
public sealed class Projector;
```

## FILIN402

**Title:** [QueryTags] matches no event tag

**Category:** `Design`

**Severity:** `Warning`

### Cause

A `[QueryTags]` value cannot be produced by any event type selected by `[QueryEventTypes]` with the same query identifier. Query tags are full literals: a fixed `[EventTag]` on an event type must equal the literal exactly, while an `[EventTag]` on a property or record parameter produces `tag:value` tags, so any literal starting with `tag:` is considered a possible match. Queries whose selected event types use hand-written `GetTags()` implementations or contain unresolved event type names are not reported. Queries without a matching `[QueryEventTypes]` attribute, or with an empty `[QueryEventTypes]` event list that allows any event type, are also not reported.

### How to fix

Remove the unmatched literal from `[QueryTags]`, or add a matching `[EventTag]` to one of the selected event types. The code fix removes only the unmatched value and removes the whole attribute when no values remain. Fix All supports document, project, and solution scopes.

Incorrect:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseCreated")]
[QueryTags("course")]
public sealed class Projector;
```

Correct:

```csharp
[EventType("CourseCreated")]
public sealed class CourseCreated([EventTag("course")] Guid CourseId);

[QueryEventTypes("CourseCreated")]
[QueryTags("course:42")]
public sealed class Projector;
```

## FILIN403

**Title:** [QueryEventTypes] is missing for query id

**Category:** `Usage`

**Severity:** `Warning`

### Cause

A `[QueryTags]` or `[QueryTagParameters]` attribute uses a query identifier that no `[QueryEventTypes]` attribute on the same type uses. An omitted query identifier is treated as `0`. An empty `[QueryEventTypes]` event list is a valid declaration that allows any event type.

### How to fix

Add `[QueryEventTypes(queryId)]` with an empty event list to allow any event type, change the query identifier to an identifier used by an existing `[QueryEventTypes]` attribute on the same type, or remove the `[QueryTags]` or `[QueryTagParameters]` attribute. The code fix offers all three options, with a separate change action for each existing identifier. Fix All supports document, project, and solution scopes.

Incorrect:

```csharp
[QueryTags(1, "course")]
public sealed class Projector;
```

Correct:

```csharp
[QueryEventTypes(1)]
[QueryTags(1, "course")]
public sealed class Projector;
```

## FILIN404

**Title:** Projector is missing [QueryEventTypes]

**Category:** `Usage`

**Severity:** `Warning`

### Cause

A class or struct implements `Filin.IProjector<TState>` but has no `[QueryEventTypes]` attribute. The projector query has no declared event type selection; an empty `[QueryEventTypes]` attribute allows any event type. Types that already use `[QueryTags]` or `[QueryTagParameters]` with a non-zero query identifier are left to `FILIN403`, which reports the missing query declaration on those attributes.

### How to fix

Add `[QueryEventTypes]` without arguments to allow any event type. The code fix adds the attribute while preserving existing attributes and documentation. Fix All supports document, project, and solution scopes.

Incorrect:

```csharp
[ProjectorId("CreateCourse")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

Correct:

```csharp
[ProjectorId("CreateCourse")]
[QueryEventTypes]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

## FILIN501

**Title:** [EventTag] is ignored by the projector

**Category:** `Design`

**Severity:** `Warning`

### Cause

A type implementing `ICommand<TState>` or `IQuery<TProjection>` declares an `[EventTag]` that no corresponding `IProjector<T>` consumes through `[QueryTagParameters]`. A property or record-constructor parameter tag defines a dynamic `tag:value` prefix; a type-level tag defines a fixed tag. A tag is considered used when a projector source tag (the parameter name, or `From` when specified) matches that prefix. `[QueryTags]` literals are not considered because they do not read tags from `GetTags()`.

When the command or query is declared in another project, the diagnostic is reported on the source projector in the project that references the contract. The analyzer reads the referenced command/query metadata and skips types with a hand-written `GetTags()` implementation; generated methods are recognized by their `[GeneratedCode]` attribute.

### How to fix

Remove the `[EventTag]` attribute, or for a property or record-constructor parameter replace its value with one of the source tags used by `[QueryTagParameters]` in a matching projector. Type-level fixed tags only offer removal because a bare parameter name would not produce the required `tag:value` form. For a cross-project diagnostic, the fixer locates the contract document in the solution and edits it. If the contract comes from a package without source in the solution, the diagnostic has no code fix. The fixer preserves other attributes and documentation, and Fix All supports removing unused tags across a document, project, or solution.

Incorrect:

```csharp
public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("name")] string Name) : ICommand<CreateCourseState>;

[QueryTagParameters("course")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

Correct:

```csharp
public sealed partial record CreateCourse(
    [EventTag("course")] Guid CourseId,
    [EventTag("course")] string Name) : ICommand<CreateCourseState>;

[QueryTagParameters("course")]
public sealed partial class CreateCourseProjector : IProjector<CreateCourseState>;
```

## FILIN502

**Title:** Invalid tag name

**Category:** `Naming`

**Severity:** `Warning`

### Cause

A tag value in `[EventTag]`, `[QueryTags]`, `[QueryTagParameters]`, or the `From` property of `[QueryTagParameters]` is `null`, empty, or contains only whitespace; starts or ends with a whitespace character; contains a control character (`\t`, `\r`, `\n`, and similar); contains an invisible Unicode formatting character such as a zero-width space; or contains a line or paragraph separator (`U+2028`, `U+2029`). Printable Unicode space separators (category `Zs`, for example a regular space or NBSP) are allowed only inside a tag, between non-whitespace characters. A tag must not end with `:`: Filin adds `:` itself as the separator between a tag prefix and its value, so a trailing `:` produces an empty suffix or a double separator.

### How to fix

Remove invalid characters and trailing `:`, and trim leading and trailing whitespace. The code fix can replace the invalid value with the sanitized tag, or remove it. Removing the only value of `[QueryTags]` or `[QueryTagParameters]` removes the whole attribute; removing an invalid `[EventTag]` removes the attribute, and removing an invalid `From` removes only the named `From` argument. Fix All supports document, project, and solution scopes.

Incorrect:

```csharp
[EventTag(" course: ")]
public sealed class CourseCreated;

[QueryTagParameters("course:")]
public sealed partial class CourseProjector : IProjector<CourseState>;

[QueryTagParameters("student", From = "new-student:")]
public sealed partial class StudentProjector : IProjector<StudentState>;
```

Correct:

```csharp
[EventTag("course")]
public sealed class CourseCreated;

[QueryTagParameters("course")]
public sealed partial class CourseProjector : IProjector<CourseState>;

[QueryTagParameters("student", From = "new-student")]
public sealed partial class StudentProjector : IProjector<StudentState>;
```
