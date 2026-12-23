# AGENTS.md

## Repository at a glance

- .NET 10 (`global.json` pins SDK `10.0.405`, `rollForward: latestFeature`), C# `preview`, `.slnx` solutions. `global.json` opts into Microsoft.Testing.Platform, so `dotnet test` uses MTP/xUnit v3 options, not VSTest.
- Shipped packages (`src/`):
  - `Filin.Abstractions` (`src/Filin.Abstractions/src`): primitives, attributes, interfaces.
  - `Filin` (`src/Filin/src`): mediator/command/query pipeline and JSON storage serializer.
  - `Filin.EventStore.Postgres` / `Filin.ProjectionStore.AdoNet`: PostgreSQL implementations; packaged schema lives in `src/<project>/src/Scripts/PostgreSQL-*.sql`.
- `Filin.Generators` is at `src/Filin.Abstractions/gen/Filin.Generators/Filin.Generators.csproj` (not under `src/Filin.Generators/`).
- `src/Common` files are `<Compile Include="$(CommonDir)...">`-linked into provider projects, not a standalone project.
- `eng/Release.Automation` is the Nuke release/pack pipeline (plus its tests).
- `playground/` contains nine DCB example domains (`*.Contract` + domain project each), the `Playground.Web` host, and `Playground.Web.Tests`; `docs/en/examples/` and `docs/ru/examples/` document the same examples.
- `samples/QuickStart/` is a compilable Quick Start application (domain + Web host + tests). `benchmarks/Filin.Benchmarks/` is the benchmark console app. `docs/en/` and `docs/ru/` are mirrored English/Russian documentation trees; `QuickStart.Tests` verifies file parity and snippet synchronization against the sample.
- CI runs `markdownlint-cli2` and `lychee` in a separate `docs` job; the manual `.github/workflows/benchmarks.yml` workflow runs the load benchmark and uploads artifacts. `PackageReadmeFile` is wired automatically by root `Directory.Build.targets` for packable projects containing `README.md`.
- Database schema/procedures are duplicated between the packaged scripts (`src/*/src/Scripts/`) and the Docker/test DB init scripts (`postgres/init/*.sql`, split into roles/ownership/partitions/cron). Keep both in sync when changing SQL.

## Build, format, test

CI (`.github/workflows/ci.yml`) is the source of truth. It copies `Filin.slnx` to `ci.slnx` and removes `docker-compose.dcproj` first; `ci.slnx` is generated/untracked, so do not treat it as an editable source file. For local CLI builds/tests, use an equivalent solution without the `.dcproj` or target individual projects.

```bash
dotnet restore ci.slnx
dotnet format ci.slnx --verify-no-changes --no-restore --exclude src/Filin/tests/ src/Filin.Abstractions/tests/ playground/ samples/ benchmarks/
dotnet format ci.slnx --verify-no-changes --no-restore --include src/Filin/tests/ src/Filin.Abstractions/tests/ playground/ samples/ benchmarks/ --exclude-diagnostics CS0246 CS0535
dotnet build ci.slnx -c Release
dotnet test --solution ci.slnx -c Release --filter-not-trait "Category=Integration" --ignore-exit-code 8
dotnet test --solution ci.slnx -c Release --filter-trait "Category=Integration" --ignore-exit-code 8
```

- Formatting must run as two passes: test/playground code depends on source-generated members that the first pass cannot resolve.
- Release is strict: `TreatWarningsAsErrors` (non-Debug), `AnalysisMode=All`, `EnforceCodeStyleInBuild`, XML docs (`GenerateDocumentationFile`) and PublicAPI analyzer rules (`RS0016` etc.) are errors. Debug relaxes warnings, so verify with `-c Release`.
- Single test: `dotnet test --project src/Filin/tests/Filin.Tests.csproj -c Release --filter-method "Filin.Tests.MediatorTests.SendAsync_ValidCommand_ShouldExecuteSuccessfully"`. Available xUnit v3 MTP filters include `--filter-class`, `--filter-method`, `--filter-namespace`, `--filter-trait`, `--filter-not-trait`.
- MTP exit code `8` means "no tests matched the filter" (e.g. integration filter on unit-only projects); CI ignores it with `--ignore-exit-code 8`.

## Integration tests and playground

- Unit tests need no PostgreSQL; EventStore unit tests use fake command/data reader types under `src/Filin.EventStore.Postgres/tests/Internal`.
- Integration tests are the `*IntegrationTests.cs` files in `playground/Playground.Web.Tests`, tagged `[Trait("Category", "Integration")]`. `DockerComposeFixture` (assembly fixture) runs `docker compose -p filin-playground-tests --profile test -f docker-compose.yml -f docker-compose.test.yml up -d --build`, waits for `/health` at `http://localhost:8880`, and tears down with `down -v`.
- Running integration tests requires Docker and a root `.env` copied from `.env.example`. `postgres/init/00-init.sh` aborts if `PG_CRON_WORKER_PASSWORD`, `EVENT_STORE_APP_PASSWORD`, or `PROJECTION_STORE_APP_PASSWORD` is empty.
- Set `TEST_BACKEND_URL` to test an already running backend and skip Docker Compose; set `DOCKER_COMPOSE_NO_BUILD=1` to reuse existing images. Run the host locally with `dotnet run --project playground/Playground.Web`; `docker compose --profile develop up -d` adds pgAdmin.
- The Playground DB image (`Dockerfile`) installs `pg_cron` and executes `postgres/init/*.sql` in alphabetical order.

## Source generator and public API

- `Filin.Generators` must target `netstandard2.0` (`GeneratorProjects.targets` enforces this) and is packed into the `Filin.Abstractions` NuGet package as an analyzer; it is not a separately shipped package. `Filin.Tests` references it with `<OutputItemType>Analyzer</OutputItemType>`; generator tests live in `src/Filin.Abstractions/tests/Filin.Generators.Tests` and reference it as a normal project.
- Every type implementing `Filin.IDecider<TCommand, TState>` must be marked with `[Decider]` directly on that type. The generator discovers deciders only through `Filin.DeciderAttribute`; without it the decider is silently ignored. Analyzer `FILIN002` reports a warning for missing attributes, and the code fix in `Filin.CodeFixes` adds `[Decider]` (including Fix All across a document/project/solution). Conversely, `FILIN003` warns when `[Decider]` is present on a type that does not implement `IDecider<,>`; its fixer can remove the attribute or add `IDecider<TCommand, TState>` only from valid `public static DecideResult Decide(...)` signatures: a two-parameter `Decide(command, state)` fixes the exact pair, a single-parameter `Decide(command)` infers state from the command's `ICommand<TState>` implementation, and no valid `Decide` method means no implement action (it does not generate `Decide` methods). Keep decider examples, tests, playground/sample code, and docs annotated.
- Every `[QueryEventTypes]` value must name an event type declared with `[EventType]` in the current compilation or a referenced assembly, matching the exact canonical name including version (`Name` for version 0 and `Name@Version` for non-zero versions). Analyzer `FILIN006` reports undeclared names and versions; its fixer can remove the invalid value (and the whole attribute when empty), replace it with an existing version of the same base name, or replace it with a similar declared event name. Event type names in both `[EventType]` and `[QueryEventTypes]` must be non-empty and must not contain any whitespace character (leading, trailing, or internal); analyzer `FILIN007` reports invalid names, and its fixer can remove the invalid value/attribute or replace the name after removing whitespace. Keep query and event examples, tests, playground/sample code, and docs consistent with valid event names and versions. Every `[EventType]` declaration must be used by at least one `[QueryEventTypes]` attribute in the current compilation or a referenced assembly, matching the exact canonical name including version; analyzer `FILIN008` reports unused event types, and its fixer removes the `[EventType]` attribute while preserving other attributes and trivia. Canonical event type names declared with `[EventType]` must be unique across the current compilation and referenced assemblies; analyzer `FILIN009` reports duplicate declarations, and its fixer increases the version to the next unused version for the same base name (Fix All assigns distinct versions to all fixed declarations). Every `[QueryTagParameters]` value must match a tag that at least one event type selected by `[QueryEventTypes]` with the same query identifier can produce; analyzer `FILIN010` reports unmatched parameters (comparing tag prefixes and ignoring `From`), and its fixer removes the value or the whole attribute when empty. Every `[QueryTags]` literal must be producible by at least one event type selected by `[QueryEventTypes]` with the same query identifier; analyzer `FILIN011` reports unmatched literals (exact fixed tags or possible `tag:value` tags), and its fixer removes the value or the whole attribute when empty. Both rules skip queries with unresolved event type names or selected event types whose tags come from hand-written `GetTags()` implementations; keep analyzer tests, resources, and docs in sync.
- Every type implementing `Filin.IProjector<TState>` must be marked with `[ProjectorId]` directly on that type. The generator discovers projectors only through `Filin.ProjectorIdAttribute`. Analyzer `FILIN004` reports missing attributes; its fixer adds `[ProjectorId("...")]`, deriving the default name from the type name by trimming a trailing `Projector` and then a trailing `State` (for example, `CreateCourseStateProjector` becomes `[ProjectorId("CreateCourse")]`). Conversely, `FILIN005` warns when `[ProjectorId]` is present on a type that does not implement `IProjector<TState>`; its fixer can remove the attribute or add `IProjector<TState>` only when valid static `Project` methods determine the state type: `Project(DcbEventSequenced)` uses its return type, and `Project(DcbEventSequenced, TState)` requires the state parameter and return type to match. Keep projector examples, tests, playground/sample code, and docs annotated.
- Diagnostic IDs are defined once as internal constants in `Filin.Generators.DiagnosticDescriptors`; descriptors, the `Filin.CodeFixes` provider (which references `Filin.Generators` and accesses internals via `InternalsVisibleTo`), and tests must reuse those constants instead of duplicating string literals. `AnalyzerReleases.Unshipped.md` remains the release-tracking metadata entry.
- Repo projects that reference `Filin.Generators.csproj` as an `Analyzer` must also reference `Filin.CodeFixes.csproj` as an `Analyzer` (`ReferenceOutputAssembly=false`, `OutputItemType=Analyzer`); otherwise IDE code fixes are not loaded. NuGet consumers get both from the package automatically.
- Analyzer and code fix diagnostics are localized through `.resx` resources (`Resources.resx` English neutral fallback + `Resources.ru.resx` Russian). When adding or changing diagnostic titles/messages or code fix titles, update both resource files and keep placeholders identical; do not hardcode localizable strings in descriptors or providers. Satellite assemblies are packed under `analyzers/dotnet/cs/ru`. Follow `.opencode/skills/filin-analyzer/SKILL.md` for DiagnosticDescriptor metadata, localization, documentation, and code fix rules.
- Every source and generator project under `src/` has `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` (with `#nullable enable`). Any public API addition/change must be added to `PublicAPI.Unshipped.txt`; the release pipeline promotes Unshipped to Shipped on Stable releases, so do not promote manually.
- `GetTags()`, `ToDcbEvent()` and type manifests used by tests/playground are source-generated; rebuild after generator changes before chasing downstream compile errors.

## MSBuild/project conventions

- Central package management is enabled in `Directory.Packages.props` (with transitive pinning): use `<PackageReference Include="..." />` without `Version` in project files.
- Path/name conventions in root `Directory.Build.props`: a project under a `tests/` directory ending in `.Tests` is a test project (nullable defaults to `annotations`); a project whose directory or parent directory is `gen` is a generator project; everything else is a source project. `InternalsVisibleTo` is auto-added for `$(MSBuildProjectName).Tests`. On net8+ source projects set `IsAotCompatible=true` by default.
- `NetCurrent` and `NetMinimum` are both `net10.0` currently.
- The window/repo structure may have uncommitted work; check `git status` before modifying shared interfaces or generator files.

## Release automation

- `./build.sh` / `build.cmd` invoke the Nuke release pipeline (`eng/Release.Automation`, default target `Pack`), not a normal dev build. It cleans `artifacts/<Configuration>`, computes per-project versions, packs into `artifacts/<Configuration>`, and with `--channel Beta|Rc|Stable` rewrites `Versions.props` (and promotes `PublicAPI.Unshipped.txt` to Shipped on Stable). Avoid running it for routine verification.
- Version bumps are derived from git history per project using tags `<ProjectName>-vX.Y.Z`: commits touching project paths or changing referenced package versions in `Directory.Packages.props` trigger a bump; `!`/`BREAKING CHANGE` or PublicAPI removals are major; `feat:` or new `PublicAPI.Unshipped.txt` entries are minor; otherwise patch. Use conventional commit prefixes (`feat:`, `fix:`, `refactor:`) deliberately.
- `Versions.props` is release metadata maintained by this pipeline; do not hand-edit it unless doing release work.
