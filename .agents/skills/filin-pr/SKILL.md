---
name: filin-pull-request
description: Use when drafting, creating, or updating a GitHub pull request for Filin, including committing pending changes when needed, choosing a title, filling .github/pull_request_template.md from the branch diff, and running gh commands
---

# Filin Pull Request

Use this skill when the user asks to prepare a PR title or description, fill the PR template, create a PR, or update an existing PR in Filin.

Mechanical analysis and template handling live in `eng/scripts/pr.sh` (use `eng/scripts/pr.cmd` from cmd/PowerShell). Template-only validation used by CI also lives there and in `.github/workflows/pr-template.yml`. Do not re-read `AGENTS.md`, `CONTRIBUTING.md`, `.github/workflows/ci.yml`, `.github/workflows/pr-template.yml`, `eng/scripts/`, or copy the template manually unless the script reports ambiguity or a `TODO(template)` placeholder.

`pr.sh` only analyzes committed changes (`merge-base..HEAD`) and never creates commits itself.

## 1. Prepare the worktree

Check the worktree before gathering PR facts:

```bash
git status --short
```

- If the worktree is clean, continue to the next step.
- If there are uncommitted changes that clearly belong to the requested PR and the user asked to create or update the PR, commit them yourself:
  - review the relevant diff and stage only the intended paths explicitly with `git add -- <paths>`; do not use `git add -A`, `git add .`, or `git commit -a`;
  - inspect `git diff --cached` and omit unrelated files, temporary PR body files, build artifacts, and secrets;
  - use a concise English imperative Conventional Commit message; split unrelated logical changes into separate commits when needed;
  - do not bypass hooks or use `--no-verify`;
  - re-run `git status --short` after committing.
- If the request is only to draft or validate a description, or ownership of the changes is mixed or ambiguous, leave them uncommitted, list the paths, and ask the user whether to include them.
- Never commit unrelated changes; tell the user they remain excluded from the PR.

## 2. Check patch coverage

Before drafting or creating a PR, run the patch coverage check on the branch diff:

```bash
./eng/scripts/coverage-diff.sh
```

Use `eng/scripts/coverage-diff.cmd` from cmd/PowerShell. The script compares the working tree (including untracked C# files) against the merge base of the base branch, builds Release, runs the unit tests with Cobertura coverage on net10.0 and net11.0 (the same reports CI uploads to Codecov), and checks line and branch coverage of changed/added coverable lines. It reads the patch target/threshold from the repository Codecov config when present and otherwise uses Codecov's default 80% patch target.

- Pass `--base <branch>` (for example `--base origin/main`) when the base differs from the existing PR base or `main`.
- The script prints per-file and total changed-line/branch coverage plus uncovered changed lines, and exits non-zero when patch line or branch coverage is below the required threshold.
- If it fails, add or update tests to cover the missing changed lines/branches, rerun the script, and do not open the PR until it passes. Use `--no-run` only to reuse existing reports from a current build/run.
- Report the coverage check result and rerun command in the PR testing/verification section when relevant.

## 3. Gather facts

```bash
./eng/scripts/pr.sh context
```

The script resolves the base branch (existing PR base or `main`), inspects committed changes only, warns about uncommitted changes and a stale local base, and prints compact facts: commits, breaking markers, issue references, changed files, PublicAPI/Versions/CHANGELOG facts, suggested title, and paths to the saved full diff and commit messages.

- Pass `--base <branch>` (for example `--base origin/main`) when the script warns that the local base is behind the remote.
- Read saved files only when needed; use `./eng/scripts/pr.sh context --base <base> --file <path>` for one file's diff instead of loading the whole diff.
- Never invent issue numbers, test results, breaking changes, or user-facing impact that facts and diff do not support.
- Include staged/unstaged changes only if committed or the user explicitly wants them described; warn when uncommitted changes are excluded.
- If `pr.sh` warns that uncommitted changes are excluded from the PR diff, handle them as described above before drafting: commit changes that belong to the PR or confirm they should be excluded.

## 4. Draft the body

```bash
./eng/scripts/pr.sh draft --out <temp-file> --base <base> [--ran-format] [--ran-unit] [--ran-integration]
```

Write the body to a temporary file outside the repository. Pass `--ran-format`, `--ran-unit`, or `--ran-integration` only for checks that actually ran in this session (or that the user explicitly confirms). The script preserves the current template structure and fills factual sections and checkboxes.

Edit the draft before validation:

- **Summary**: English, concise; explain what changed and why, group related changes, emphasize user-visible behavior, and mention notable docs, localization, tests, or migration effects.
- **Related issues**: keep extracted links such as `Closes #123`; otherwise keep `None linked in the commits.`
- **Type of change**: verify the scripted choices against the diff; check only types proven by the change. A feature PR may also be `Refactoring / tech debt` when it restructures code or IDs.
- **Testing / verification**: check formatting/unit/integration only when actually run. Mention tests added or updated and special coverage. Integration tests require Docker, a root `.env`, and `Category=Integration`; say when they are not applicable or not run. When checks were not run, keep boxes unchecked and keep the relevant commands list.
- **Breaking changes and public API**: turn factual notes into a concrete description of what users must change. If there are none, write `None`. Public API additions belong in `PublicAPI.Unshipped.txt` and are not promoted to `Shipped` manually. Analyzer rule changes belong in `AnalyzerReleases.Unshipped.md` and are not moved to `Shipped` manually. Flag manual `eng/Versions.props`/`CHANGELOG.md` edits and review analyzer diagnostic IDs/severities for breakage.
- **Checklist**: check test/docs items only when the diff adds or updates tests or docs/examples. Check the guidelines item only after confirming the change follows `CONTRIBUTING.md`.
- **Release notes**: summarize notable user-facing changes and migration steps for breaking changes. Keep the metadata checkbox only when neither `eng/Versions.props` nor `CHANGELOG.md` changed; do not hand-edit them.
- **AI assistance**: replace the `TODO(AI assistance)` placeholder with the actual tools and scope used for this PR work, or write `None`. Keep it factual and concise.

## 5. Choose the PR title

Follow [Conventional Commits](https://www.conventionalcommits.org/): prefixes such as `feat:`, `fix:`, `refactor:`, `docs:`, `test:`, and `chore:`, in English, concise (about 72 characters or fewer), and imperative. Use `!` only for breaking changes (`feat!: ...`) and explain the break in the body.

Breaking changes include removed/renamed public API, diagnostic ID/severity changes that break configuration, analyzer behavior requiring code updates, and release-visible contract changes. Choose the type from the actual change, not the number of commits. Refine the script's title candidate as needed.

## 6. Validate and publish

```bash
./eng/scripts/pr.sh validate <file> --base <base> [--ran-format] [--ran-unit] [--ran-integration]
```

Fix every validation error. Validation checks template headings/checkboxes, comments/placeholders, empty sections, line endings, release-metadata claims, and that checked test boxes match the passed `--ran-*` flags. Re-run validation after any edit.

For the template-only checks that CI runs (without git diff or `--ran-*` flags), use:

```bash
./eng/scripts/pr.sh validate-template <file>
```

`validate` includes these template checks plus the diff/fact checks. CI runs `validate-template` on PR `opened`, `edited`, `reopened`, and `synchronize` events (`.github/workflows/pr-template.yml`); `.github/workflows/pr-template-comment.yml` then creates or updates a single bot comment with the validation errors, or removes that comment when the description passes.

If any `pr.sh` command warns about uncommitted changes that belong to the PR, stop, commit them, and rerun the command.

### Create

```bash
./eng/scripts/pr.sh create <file> --base <base> --title "<title>" [--push] [--ran-format] [--ran-unit] [--ran-integration]
```

The script checks `gh` authentication, rejects a duplicate open PR, refuses a branch behind its upstream, and reports the PR URL. Push (`--push`) only when the user asked to create the PR or explicitly approved pushing; never force-push.

### Update

When the script reports an existing PR, `context` saves its current body. Read that file first and merge needed changes into the new body. Unless the user explicitly asked to replace the whole description, preserve manually written details.

```bash
./eng/scripts/pr.sh update <file> [--title "<title>"] [--pr <number>] [--ran-format] [--ran-unit] [--ran-integration]
```

Use `--title` only when requested or clearly needed. If uncertain about overwriting unrelated changes, show the proposed diff and ask first. If you created commits for an update, push them only when the user asked to include them in the PR or explicitly approved pushing; `pr.sh update` edits only the PR body/title.

Never bypass checks, dismiss reviews, modify repository settings, or print tokens/secrets from authentication output.
