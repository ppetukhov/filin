# Analyzer Rules

[English](analyzer-rules.md) | [Русский](../ru/analyzer-rules.md)

Filin ships Roslyn analyzers for source generation and decider contracts. Each rule has a stable ID, the standard `Usage` category, and `Warning` severity. Diagnostics and their descriptions are localized for English and Russian IDE locales.

## FILIN001

**Title:** Source-generated types must be partial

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

## FILIN002

**Title:** IDecider implementations require [Decider]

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

## FILIN003

**Title:** [Decider] requires IDecider implementation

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
