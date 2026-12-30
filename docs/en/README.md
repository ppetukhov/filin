# Filin Documentation

[English](README.md) | [Русский](../ru/README.md)

- [Getting Started](getting-started.md) — installation, database setup, configuration, and a walkthrough of the sample application.
- [Architecture](architecture.md) — DCB concepts, command and query lifecycles, persistence behavior, and trade-offs.
- [Chained Reads](chained-reads.md) — chained projector contracts, attributes, stage tag sources, fixed-point runtime, checkpoint consistency, glossary, limitations and resolved design decisions.
- [Benchmarks](benchmarks.md) — benchmark methodology, local and GitHub Actions runs.
- [Analyzer Rules](analyzer-rules.md) — Roslyn analyzer diagnostics, categories, severities, and code fixes for decider and projector contracts (including chained projectors).
- [Examples](examples/README.md) — nine DCB example domains implemented with Filin, including courses, bike rental, invoicing, library loans, OTP tokens, idempotency, reviews, and unique usernames.

The compilable sample referenced by the guides lives in [`samples/QuickStart`](../../samples/QuickStart). Standalone DCB examples and their solutions are listed in [`samples/README.md`](../../samples/README.md).
