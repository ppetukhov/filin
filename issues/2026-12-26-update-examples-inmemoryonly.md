Part of #62.

## Summary
Actualize the repository examples and related repository skills to reflect and demonstrate the new per-projector `InMemoryOnly` option (`[Projector(..., InMemoryOnly = true)]`). The core feature, package READMEs, and primary docs were added in #62; this task covers the remaining examples and skills.

## Selection Criterion for InMemoryOnly
All projections are derived from the event log, so `InMemoryOnly` is not chosen by "read-model vs decision-state" role. It is chosen when:
- the projection is one-shot/ephemeral; or
- empirically only a few small events contribute to it, so `IProjectionStore` load/save overhead is more expensive than replaying those events from the event log.

Large, long-lived, or unbounded projections (for example list/aggregate views and entity views whose event stream grows over time) remain persisted.

## Scope
- `playground/` — all nine example domains and `Playground.Web`.
- `samples/QuickStart/` — domain, Web host, and synchronized `getting-started` snippets.
- `docs/en/examples/` and `docs/ru/examples/` — mirrored example documentation.
- Repository skills: `.github/skills/`, `.opencode/skills/`, and `.claude/skills/generated/` (including relevant Gortex community skills) must be refreshed so their symbol/file maps and guidance reflect the updated examples, the `InMemoryOnly` criterion, and issue #62 behavior.

## Expected Changes
- Mark only one-shot/ephemeral/tiny projections with `InMemoryOnly = true`; leave unrelated and long-lived projections unchanged.
- Keep `AddProjectionStoreAdoNet()` and existing DI/config/integration-test infrastructure in place for the playground and QuickStart; do not restructure persistence wiring.
- Update example documentation, READMEs, and synchronized snippets so they match the updated projector attributes and explain the selection criterion where relevant.
- Keep English/Russian docs in parity and satisfy existing snippet-synchronization tests.
- Update relevant skills so their file/symbol maps and guidance mention the actual example projectors using `InMemoryOnly` and the cost-based selection criterion.

## Acceptance Criteria
- [x] Only one-shot/ephemeral or few-small-event projectors in `playground` and QuickStart use `InMemoryOnly = true`, with no unrelated behavioral changes.
- [x] Large/long-lived projections remain persisted, and `Playground.Web`/QuickStart still register `AddProjectionStoreAdoNet()`.
- [x] QuickStart projectors/docs demonstrate `InMemoryOnly` where appropriate, and `getting-started` snippets stay synchronized with the sample.
- [x] `docs/en/examples` and `docs/ru/examples` describe/reflect the updated examples consistently.
- [x] Relevant skills under `.github/skills/`, `.opencode/skills/`, and `.claude/skills/generated/` are actualized and consistent with the example changes.
- [x] Relevant tests and formatting checks pass (at minimum `QuickStart.Tests` doc-sync tests and affected playground builds/tests).
