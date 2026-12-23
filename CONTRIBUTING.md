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
  (currently `10.0.405`, with `latestFeature` roll-forward). The repository
  targets `net10.0` and uses C# preview features.
* [Docker](https://docs.docker.com/get-docker/) with Docker Compose for
  integration tests and the local playground.
* A PostgreSQL client is not required; the databases run in containers.

## Build and local checks

CI copies `Filin.slnx` to an untracked `ci.slnx` and removes the Docker Compose
project (`.dcproj`) before building. Do the same locally, or target individual
projects when working on a small change:

```bash
cp Filin.slnx ci.slnx
dotnet sln ci.slnx remove docker-compose.dcproj
dotnet restore ci.slnx
```

CI verifies formatting with `dotnet format`. Formatting must run as **two
passes**, because test and playground code references source-generated members
that the first pass cannot resolve:

```bash
dotnet format ci.slnx --verify-no-changes --no-restore --exclude src/Filin/tests/ src/Filin.Abstractions/tests/ playground/ samples/ benchmarks/
dotnet format ci.slnx --verify-no-changes --no-restore --include src/Filin/tests/ src/Filin.Abstractions/tests/ playground/ samples/ benchmarks/ --exclude-diagnostics CS0246 CS0535
```

To apply formatting fixes locally, run the same commands without
`--verify-no-changes`.

Build in Release configuration. Release builds are strict: warnings are
errors, `AnalysisMode` is `All`, code style is enforced (`EnforceCodeStyleInBuild`),
XML documentation is generated, and public API analyzer rules are errors.
Debug builds relax warning severity, so always verify with `-c Release`:

```bash
dotnet build ci.slnx -c Release
```

## Tests

The repository uses Microsoft.Testing.Platform with xUnit v3. MTP exit code `8`
means "no tests matched the filter" and is ignored in CI with
`--ignore-exit-code 8`.

### Unit tests

Unit tests do not need PostgreSQL. EventStore unit tests use fake `DbCommand`,
`DbDataReader`, and data source types under
`src/Filin.EventStore.Postgres/tests/Internal`.

```bash
dotnet test --solution ci.slnx -c Release --filter-not-trait "Category=Integration" --ignore-exit-code 8
```

To run a single test:

```bash
dotnet test --project src/Filin/tests/Filin.Tests.csproj -c Release --filter-method "Filin.Tests.MediatorTests.SendAsync_ValidCommand_ShouldExecuteSuccessfully"
```

Other xUnit v3 MTP filters include `--filter-class`, `--filter-namespace`,
`--filter-trait`, and `--filter-not-trait`.

### Integration tests and playground

Integration tests are the `*IntegrationTests.cs` files in
`playground/Playground.Web.Tests`, tagged with
`[Trait("Category", "Integration")]`. They require Docker and a root `.env`
copied from `.env.example`:

```bash
cp .env.example .env
dotnet test --solution ci.slnx -c Release --filter-trait "Category=Integration" --ignore-exit-code 8
```

`DockerComposeFixture` starts the stack with
`docker compose -p filin-playground-tests --profile test -f docker-compose.yml -f docker-compose.test.yml up -d --build`,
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
docker compose --profile develop up -d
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
* Database schema and procedures are duplicated between the packaged scripts
  (`src/*/src/Scripts/`) and the Docker/test database init scripts
  (`postgres/init/*.sql`, split into roles, ownership, partitions, and cron).
  Keep both copies in sync when changing SQL.
* Add or update tests for behavioral changes, and update examples and
  documentation when public behavior changes. Documentation is maintained in
  English and Russian under `docs/en/` and `docs/ru/`; both trees must contain
  the same files. Code snippets marked with `<!-- snippet:name -->` in the docs
  are verified against `samples/QuickStart` by `QuickStart.Tests`.
* Documentation checks can be run locally with
  `npx --yes markdownlint-cli2@0.25.0 "**/*.md" "!CHANGELOG.md" "#node_modules"` and
  `lychee --config .lychee.toml .`. Compile the sample and benchmark projects
  with `dotnet build samples/QuickStart/tests/QuickStart.Tests/QuickStart.Tests.csproj -c Release`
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
* Public API files are updated when the public API changes.
* Documentation, examples, or SQL scripts are updated when relevant.
* You have not hand-edited `Versions.props`, `CHANGELOG.md`, or promoted
  `PublicAPI.Unshipped.txt` entries.

There is no CLA or DCO sign-off requirement for this project. Contributions
are accepted under the [MIT License](LICENSE).

## Releases and changelog

Releases are performed by maintainers through the Nuke release pipeline:
`./build.sh` on Unix or `build.cmd` on Windows. These scripts run the default
`Pack` target, clean `artifacts/<Configuration>`, compute per-project versions
from tags and git history, and pack packages into `artifacts/<Configuration>`.
With `--channel Beta|Rc|Stable` the pipeline can also update release metadata,
and on Stable releases it promotes `PublicAPI.Unshipped.txt` to `Shipped`.

Version bumps are derived per project from tags named
`<ProjectName>-vX.Y.Z`. Commits touching a project's paths or changing
referenced package versions in `Directory.Packages.props` trigger a bump.
Breaking changes (`!` or `BREAKING CHANGE`) and PublicAPI removals are major;
`feat:` or new `PublicAPI.Unshipped.txt` entries are minor; otherwise the bump
is patch. `Versions.props` is release metadata maintained by the pipeline and
should not be hand-edited. Changelog sections are generated on release; do not
edit `CHANGELOG.md` manually.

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
