---
name: Filin Analyzer Rules
description: Use when adding or changing Roslyn diagnostic analyzers, DiagnosticDescriptors, analyzer localization resources, analyzer docs, or code fixes in Filin
---

# Filin Analyzer Rules

Use this skill whenever you add a diagnostic rule, change an existing `DiagnosticDescriptor`, update analyzer resources or documentation, or add a code fix in `Filin.CodeFixes` (including chained projector rules `FILIN206`, `FILIN207`, `FILIN208` and the chained-aware projector/tag rules `FILIN203`, `FILIN204`, `FILIN205`, `FILIN401`, `FILIN403`, `FILIN404`, `FILIN501`).

## 1. Separate title and messageFormat

`DiagnosticDescriptor` has two different text fields with different responsibilities:

- `title` is the short rule name shown in the error list, rule settings, and documentation. Keep it to roughly 3-6 words. Do not end it with a period and do not put placeholders such as `{0}` in it.
- `messageFormat` describes the concrete problem at the diagnostic location. It may contain placeholders such as `{0}`, `{1}` for type, member, or parameter names. End it with a period. If the message has multiple sentences, follow Roslyn rule RS1032 and keep each sentence complete.

| Field | Bad | Good |
| --- | --- | --- |
| `title` | `Type implementing IDecider must be marked with [Decider]` | `IDecider implementations require [Decider]` |
| `messageFormat` | `Incorrect type` | `Type '{0}' implements Filin.IDecider<TCommand, TState> but is not marked with [Decider]. Add the attribute so the source generator can discover it.` |

## 2. Make messages actionable

A good message answers both questions: what is wrong and what should be done.

- Quote concrete identifiers with straight single quotes: `Type '{0}'`, `Method '{0}'`, `Parameter '{0}'`.
- Avoid vague phrases such as `Invalid call`. State the violated contract and the expected action.
- Use imperative wording or a clear contract statement, for example:
  - `Remove the unused parameter '{0}'.`
  - `Type '{0}' must implement IDisposable.`
  - `Mark type '{0}' as partial so the generator can add GetTags().`

## 3. Provide description and helpLinkUri

Every public diagnostic descriptor must set:

- `description` — a localized explanation of why the rule exists and what problem it prevents.
- `helpLinkUri` — an absolute link to the rule documentation page. In Filin, link to `https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#<lowercase-rule-id>`, for example `#filin201`.

The link makes the diagnostic ID clickable in Visual Studio and Rider. When adding a rule, add its section to both `docs/en/analyzer-rules.md` and `docs/ru/analyzer-rules.md`.

## 4. Choose category and severity

- `category`: use a standard developer-facing Roslyn category: `Design`, `Usage`, `Performance`, `Security`, `Reliability`, `Maintainability`, `Style`, or `Naming`. Do not invent custom categories such as `Filin.*` or a unique category for each rule. Choose by meaning: domain design errors (decider/projector contracts, event type catalog, query selection, tags) use `Design`; source-generation mechanics use `Usage`; identifier naming constraints use `Naming`. The category is independent of the ID block.
- `defaultSeverity`:
  - `Error` only when the code is guaranteed to fail at runtime or cause a security leak.
  - `Warning` for potential bugs, performance problems, or broken API/source-generation contracts.
  - `Info` (Suggestion) for style recommendations and refactoring. `Info` diagnostics do not break builds with `TreatWarningsAsErrors` and appear as non-blocking IDE suggestions.

When adding, removing, or changing a rule's metadata, update `AnalyzerReleases.Unshipped.md` in `src/Filin.Abstractions/gen/Filin.Generators/` to match the descriptor. Do not edit `AnalyzerReleases.Shipped.md` manually; the release pipeline promotes unshipped entries into a versioned release section on Stable releases.

## 5. Localize diagnostics and code fix titles

Pass `LocalizableResourceString` instances to `title`, `messageFormat`, and `description`; do not hardcode strings in descriptors.

In Filin:

- Analyzer resources live in `src/Filin.Abstractions/gen/Filin.Generators/Resources.resx` (English neutral fallback) and `Resources.ru.resx` (Russian).
- Use a static `ResourceManager` bound to `Filin.Generators.Resources` and create `LocalizableResourceString` with the resource key and `typeof(DiagnosticDescriptors)`.
- Keep placeholders identical across languages.
- Translate `title`, `messageFormat`, and `description` in both files.
- Code fix action titles are localized in `src/Filin.Abstractions/gen/Filin.CodeFixes/Resources.resx` and `Resources.ru.resx` using the `Filin.CodeFixes.Resources` manager.
- Satellite resource assemblies are packed under `analyzers/dotnet/cs/ru`.

Example descriptor:

```csharp
internal static readonly DiagnosticDescriptor UseVarRule = new(
    id: UseVarId,
    title: Localize("UseVarTitle"),
    messageFormat: Localize("UseVarMessageFormat"),
    category: "Style",
    defaultSeverity: DiagnosticSeverity.Info,
    isEnabledByDefault: true,
    description: Localize("UseVarDescription"),
    helpLinkUri: "https://github.com/ppetukhov/filin/blob/main/docs/en/analyzer-rules.md#filin201");
```

## Filin workflow for analyzer and code fix changes

1. Add or reuse the diagnostic ID constant in `src/Filin.Abstractions/gen/Filin.Generators/DiagnosticDescriptors.cs`. IDs are defined once there and shared with `Filin.CodeFixes` and tests; do not duplicate string literals. Allocate a new ID from the block of its topic group documented in `docs/*/analyzer-rules.md`: `1xx` source generation and partial types, `2xx` decider/projector type contracts, `3xx` event types, `4xx` query selection and query tags, `5xx` command/query/projector tags, `6xx`–`9xx` reserved. Use the next free number in the block; `FILINx00` is never used and removed numbers are not reused. The `2xx` block currently includes `FILIN206` invalid chained projector declaration, `FILIN207` invalid chain stage tag source, and `FILIN208` duplicate event type across chain stages; the next free number is `FILIN209`. When adding a new topic group, update the block table in both docs files and here.
2. Define the descriptor in `DiagnosticDescriptors` with localized title, messageFormat, and description, a standard category, severity, and helpLinkUri.
3. Add all localized strings to both `Resources.resx` and `Resources.ru.resx`; keep placeholders consistent.
4. Register the rule in `src/Filin.Abstractions/gen/Filin.Generators/AnalyzerReleases.Unshipped.md`.
5. Add a section for the rule to `docs/en/analyzer-rules.md` and `docs/ru/analyzer-rules.md`, and link the page from `docs/en/README.md` and `docs/ru/README.md` when adding a new docs page. Chained projector declaration and tag-source behavior is documented in `docs/en/chained-reads.md` and `docs/ru/chained-reads.md`. When adding or changing a contract rule, also update the analyzer contract notes in root `AGENTS.md`.
6. For chained projector rules, keep the analyzer contract aligned with the generator model: `[ChainedProjector]` requires `IChainedProjector<TState>` (`[Projector]` alone does not satisfy `FILIN203`); `[ChainStage]` ids are contiguous `1..N` in declaration order, stage projectors implement `IProjector<TStageState>` and map distinct public settable composite properties; the composite state must be an accessible non-abstract class/record class (not struct/record struct) with a public parameterless constructor (`FILIN206`); `[ChainStageTag]` supplies exactly one source per declared stage tag parameter (`FromStage` + `FromState` for earlier-stage state, or command source with optional `From`), rejects `From` with `FromStage`/`FromState`, rejects multi-parameter collection fan-out, rejects duplicate event types across stages/wildcard coexistence (`FILIN208`), and `FILIN501` counts only command-sourced `[ChainStageTag]` entries as command tag consumption. `GetStageQuery` returns empty for a null composite state and otherwise omits only query items affected by a missing source state/nullable scalar/empty collection (query empty when no items remain, independent items preserved). Chained descriptors are exempt from `FILIN404`; stage projectors remain subject to regular projector/query/tag rules.
7. Keep analyzers stateless and efficient: configure generated-code analysis with `GeneratedCodeAnalysisFlags.None`, enable concurrent execution, compare symbols with `SymbolEqualityComparer.Default`, and compare by `OriginalDefinition` for generic interfaces.
8. Put code fixes in `src/Filin.Abstractions/gen/Filin.CodeFixes/`:
   - the project references `Filin.Generators` and accesses internals through `InternalsVisibleTo`;
   - use `[ExportCodeFixProvider(..., Name = nameof(...)), Shared]`;
   - return `WellKnownFixAllProviders.BatchFixer` from `GetFixAllProvider()`;
   - use localized action titles;
   - give distinct code actions stable equivalence keys;
   - preserve trivia, existing attributes, XML documentation, and formatting.
9. Add tests in `src/Filin.Abstractions/tests/Filin.Generators.Tests/`:
   - diagnostic location, ID, severity, category, description, and helpLinkUri;
   - English, Russian, and unsupported-culture English fallback for title, message, description, and code fix titles;
   - code fix result, non-applicable cases, and Fix All behavior.
10. Verify with `./eng/scripts/verify.sh` (Release build, both `dotnet format` passes, unit tests), targeted tests via `./eng/scripts/test.sh project ...`, and `dotnet pack` (confirm analyzer, code fix, and `ru` resource assemblies are in the package).

## Review checklist

- [ ] `title` is a short rule name (3-6 words), has no trailing period, and has no placeholders.
- [ ] `messageFormat` describes the problem and the fix, quotes identifiers, and ends with a period.
- [ ] `description` explains the rule and is localized.
- [ ] `helpLinkUri` points to an existing docs anchor.
- [ ] `category` is a standard Roslyn category, and the ID belongs to the block of the rule's topic group.
- [ ] `defaultSeverity` matches the impact of the rule.
- [ ] `LocalizableResourceString` is used for title, messageFormat, and description.
- [ ] English and Russian resources are both updated and placeholders match.
- [ ] Diagnostic ID is defined once in `DiagnosticDescriptors` and reused by code fixes and tests.
- [ ] Release tracking and documentation are updated.
- [ ] Code fix titles are localized, equivalence keys are stable, and Fix All is supported.
- [ ] Tests cover localization, metadata, and the code fix.
- [ ] Chained projector rules (`FILIN206`/`FILIN207`/`FILIN208`) and chained-aware projector/tag rules (`FILIN203`/`FILIN204`/`FILIN205`/`FILIN401`/`FILIN403`/`FILIN404`/`FILIN501`) stay aligned with `docs/en|ru/chained-reads.md` and `docs/en|ru/analyzer-rules.md`.
