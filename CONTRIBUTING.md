# Contributing to Filin

Thank you for your interest in Filin! This guide explains how to set up the
repository, run the checks used by CI, follow the project conventions, and
submit a pull request.

## Ways to contribute

You can help by:

* Reporting bugs and suggesting improvements through
  [GitHub Issues](https://github.com/ppetukhov/filin/issues)
* Improving the documentation, the examples in `docs/en/examples/` /
  `docs/ru/examples/`, the sample in `samples/`, or `playground/`
* Fixing bugs, adding tests, or implementing features via pull requests
* Reviewing pull requests and participating in discussions

Please follow the [Code of Conduct](CODE_OF_CONDUCT.md) in all project spaces.
To report a security vulnerability, use GitHub's private vulnerability
reporting if it is available for this repository, or contact the maintainer
privately through GitHub (see [@ppetukhov](https://github.com/ppetukhov)); do not
open a public issue with vulnerability details.

## Prerequisites

* [.NET SDK](https://dotnet.microsoft.com/download) matching `global.json`
  (currently `11.0.101`, with `latestFeature` roll-forward). Libraries target
  `net10.0` and `net11.0`; applications target `net11.0`. The repository uses
  C# preview features.
* [Docker](https://docs.docker.com/get-docker/) with Docker Compose for
  integration tests and the local playground.
* A PostgreSQL client is not required; the databases run in containers.

## Build and local checks

Shared repository checks live in `eng/scripts/` and are used by local runs, CI,
and the release workflow so commands do not diverge. Run the scripts from the
repository root. On Windows use the matching `.cmd` wrappers (available from
`cmd.exe`/PowerShell), or run the `.sh` scripts from Git Bash or WSL.

`ci.slnx` and `release.slnx` are generated, untracked solution files.
`prepare-solution.sh ci` copies `Filin.slnx` and removes the Docker Compose
project (`.dcproj`). `prepare-solution.sh release` additionally removes
`playground/**` and test projects.

The main local check prepares the CI solution, restores packages, verifies
formatting, builds in Release, and runs unit tests:

```bash
./eng/scripts/verify.sh
```

Individual steps are available too:

```bash
./eng/scripts/prepare-solution.sh ci
./eng/scripts/restore.sh
./eng/scripts/format.sh --verify   # check formatting (both passes)
./eng/scripts/format.sh --fix      # apply formatting (both passes)
./eng/scripts/build-solution.sh
./eng/scripts/test.sh unit
./eng/scripts/test.sh integration
./eng/scripts/test.sh unit --coverage
./eng/scripts/check-docs.sh
```

Formatting must run as **two passes**, because test and playground code
references source-generated members that the first pass cannot resolve;
`format.sh` runs both passes.

Build in Release configuration. Release builds are strict: warnings are
errors, `AnalysisMode` is `All`, code style is enforced (`EnforceCodeStyleInBuild`),
XML documentation is generated, and public API analyzer rules are errors.
Debug builds relax warning severity, so always verify in Release; the scripts
use the `Release` configuration.

## Tests

The repository uses Microsoft.Testing.Platform with xUnit v3. MTP exit code `8`
means "no tests matched the filter" and is ignored in CI with
`--ignore-exit-code 8`.

### Unit tests

Unit tests do not need PostgreSQL. EventStore unit tests use fake `DbCommand`,
`DbDataReader`, and data source types under
`src/Filin.EventStore.Postgres/tests/Internal`.

```bash
./eng/scripts/test.sh unit
```

To run a single test:

```bash
./eng/scripts/test.sh project src/Filin/tests/Filin.Tests.csproj --filter-method "Filin.Tests.MediatorTests.SendAsync_ValidCommand_ShouldExecuteSuccessfully"
```

Other xUnit v3 MTP filters include `--filter-class`, `--filter-namespace`,
`--filter-trait`, and `--filter-not-trait`.

### Integration tests and playground

Integration tests are tagged with `[Trait("Category", "Integration")]`. The
`EventStorePostgresIntegrationTests` and `ProjectionStorePostgresIntegrationTests`
suites under `src/*/tests/Integration` run on both `net10.0` and `net11.0` and
start their own isolated database containers. The `playground/Playground.Web.Tests`
suites run on `net11.0` and require Docker and a root `.env` copied from
`.env.example`:

```bash
cp .env.example .env
./eng/scripts/test.sh integration
```

`DockerComposeFixture` starts the stack with
`docker compose --env-file .env -p filin-playground-tests --profile test -f eng/docker/docker-compose.yml -f eng/docker/docker-compose.test.yml up -d --build`,
waits for `/health` at `http://localhost:8880`, and tears the stack down with
`down -v`. The database init script `postgres/init/00-init.sh` aborts if
`PG_CRON_WORKER_PASSWORD`, `EVENT_STORE_APP_PASSWORD`, or
`PROJECTION_STORE_APP_PASSWORD` is empty.

Useful options for working with an existing environment:

* Set `TEST_BACKEND_URL` to test an already running backend and skip Docker
  Compose.
* Set `DOCKER_COMPOSE_NO_BUILD=1` to reuse existing images.

To run the host locally:

```bash
dotnet run --project playground/Playground.Web
```

Add pgAdmin for development with:

```bash
docker compose --env-file .env -f eng/docker/docker-compose.yml --profile develop up -d
```

## Coding standards and source generators

* Follow the existing style and `.editorconfig`; keep changes consistent with
  the surrounding code.
* Central package management is enabled in `Directory.Packages.props` with
  transitive pinning. Add package references without a `Version` attribute.
* `Filin.Generators` lives at
  `src/Filin.Abstractions/gen/Filin.Generators/Filin.Generators.csproj` and must target
  `netstandard2.0`. It is packed into the `Filin.Abstractions` NuGet package as
  an analyzer, not shipped as a separate package. Generator tests live in
  `src/Filin.Abstractions/tests/Filin.Generators.Tests`.
* `GetTags()`, `ToDcbEvent()`, and type manifests used by tests and the
  playground are source-generated. Rebuild after generator changes before
  investigating downstream compile errors.
* Every source and generator project under `src/` has
  `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` (with
  `#nullable enable`). Add any public API addition or change to
  `PublicAPI.Unshipped.txt`. Do not promote entries to `Shipped` manually;
  the release pipeline does that on Stable releases.
* Analyzer release metadata uses `AnalyzerReleases.Unshipped.md` and
  `AnalyzerReleases.Shipped.md` under
  `src/Filin.Abstractions/gen/Filin.Generators/`. Add new, removed, or changed
  analyzer rules to `AnalyzerReleases.Unshipped.md`; do not move them to
  `Shipped` manually—the release pipeline creates the versioned release section
  on Stable releases.
* Database schema and procedures are duplicated between the packaged scripts
  (`src/*/src/Scripts/`) and the Docker/test database init scripts
  (`postgres/init/*.sql`, split into roles, ownership, partitions, and cron).
  Keep both copies in sync when changing SQL.
* Add or update tests for behavioral changes, and update examples and
  documentation when public behavior changes. Documentation is maintained in
  English and Russian under `docs/en/` and `docs/ru/`; both trees must contain
  the same files. Code snippets marked with `<!-- snippet:name -->` in the docs
  are verified against `samples/QuickStart` by `QuickStart.Tests`.
* Documentation checks can be run locally with `./eng/scripts/check-docs.sh`
  (requires Node/npx for `markdownlint-cli2` and the `lychee` CLI for links).
  Compile the sample and benchmark projects with
  `dotnet build samples/QuickStart/tests/QuickStart.Tests/QuickStart.Tests.csproj -c Release`
  and `dotnet build benchmarks/Filin.Benchmarks/Filin.Benchmarks.csproj -c Release`.

## Commits and pull requests

Use [Conventional Commits](https://www.conventionalcommits.org/) prefixes such
as `feat:`, `fix:`, `refactor:`, `docs:`, `test:`, and `chore:`. Commit prefixes
matter because the release pipeline derives version bumps from history and
touching paths in a project can trigger a new version of that project. Use `!`
or a `BREAKING CHANGE` footer for breaking changes.

Before opening a pull request, make sure that:

* The change is focused and has a clear description of the problem and the
  solution.
* New or changed behavior is covered by tests.
* `dotnet format` (both passes), `dotnet build -c Release`, and the relevant
  tests pass locally.
* Public API files and analyzer release tracking files are updated when they
  change.
* Documentation, examples, or SQL scripts are updated when relevant.
* You have not hand-edited `eng/Versions.props`, `CHANGELOG.md`, or promoted
  `PublicAPI.Unshipped.txt` / `AnalyzerReleases.Unshipped.md` entries.

There is no CLA or DCO sign-off requirement for this project. Contributions
are accepted under the [MIT License](LICENSE).

## Releases and changelog

Releases are performed by maintainers through the Nuke release pipeline:
`./build.sh` on Unix or `build.cmd` on Windows. The GitHub release workflow runs
`./eng/scripts/verify.sh` as a preflight and creates the release solution with
`./eng/scripts/prepare-solution.sh release` before invoking the pipeline. The
pipeline runs the default `Pack` target, cleans `artifacts/<Configuration>`,
computes per-project versions from tags and git history, and packs packages into
`artifacts/<Configuration>`. With `--channel Beta|Rc|Stable` the pipeline can
also update release metadata, and on Stable releases it promotes
`PublicAPI.Unshipped.txt` to `Shipped` and moves analyzer entries from
`AnalyzerReleases.Unshipped.md` to a versioned section in
`AnalyzerReleases.Shipped.md`.

Version bumps are derived per project from tags named
`<ProjectName>-vX.Y.Z`. Commits touching a project's paths (including generator
projects packed into the package) or changing referenced package versions in
`Directory.Packages.props` trigger a bump. Breaking changes (`!` or
`BREAKING CHANGE`), PublicAPI removals, and removed analyzer rules are major;
`feat:`, new `PublicAPI.Unshipped.txt` entries, and new/changed
`AnalyzerReleases.Unshipped.md` entries are minor; otherwise the bump is patch.
`eng/Versions.props` is release metadata maintained by the pipeline and should
not be hand-edited. Changelog sections are generated on release; do not edit
`CHANGELOG.md` manually.

Do not run the release scripts for routine verification—use the build, format,
and test commands above instead.

## AI-assisted contributions

AI coding assistants are welcome. The repository includes
[AGENTS.md](AGENTS.md) with practical guidance about repository structure,
build commands, generator details, and public API rules for both humans and
agents.

If you use an AI assistant, you remain responsible for the contribution:
understand the generated changes, verify them with the same checks and review
standards as any other contribution, and disclose that assistance when it is
material to the change.

## Questions

If something in this guide is unclear or seems out of date, open an issue on
[GitHub](https://github.com/ppetukhov/filin/issues).
