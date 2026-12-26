---
name: Filin Pull Request
description: Use when drafting, creating, or updating a GitHub pull request for Filin, including choosing a title, filling .github/pull_request_template.md from the branch diff, and running gh commands
---

# Filin Pull Request

Use this skill whenever the user asks to prepare a PR title or description, fill the PR template, create a PR, or update the body of an existing PR in Filin.

## 1. Read the project sources of truth

Read these files before writing or editing PR content:

- `.github/pull_request_template.md` — preserve its headings, order, and checkboxes exactly; do not leave HTML comments in the filled body.
- `CONTRIBUTING.md` — commit conventions, local checks, and public API/release rules.
- `AGENTS.md` — repository-specific build, test, analyzer, docs, and release rules.
- `.github/workflows/ci.yml` — authoritative CI flow.
- `eng/scripts/` — shared commands used by local checks, CI, and the release workflow.

Do not copy the template into this skill; always read the current template so changes to it are respected.

## 2. Determine the PR scope and base branch

Inspect the repository before drafting:

```bash
git status --short --branch
git remote -v
git branch -vv
```

Determine the base branch:

- If a PR already exists for the current branch, use its `baseRefName` from `gh pr list --head <branch> --state all --json number,title,baseRefName,state,url`.
- Otherwise use `main` unless the user specifies another base.

Collect the full change context relative to the merge base:

```bash
BASE=<base-branch>
git log --oneline --reverse "$BASE"..HEAD
git log --format='%h%n%B' "$BASE"..HEAD
git diff --stat "$BASE"...HEAD
git diff "$BASE"...HEAD
```

Rules:

- Use the merge base (`BASE...HEAD`) for the PR diff, not just the last commit.
- Include staged and unstaged changes only if they are committed or the user explicitly wants an uncommitted worktree described; warn about uncommitted changes.
- Inspect commit bodies for `BREAKING CHANGE`, issue references, and release-pipeline markers.
- Do not invent issue numbers, test results, breaking changes, or user-facing impact that is not supported by the commits or diff.

## 3. Choose the PR title

Follow [Conventional Commits](https://www.conventionalcommits.org/) as required by `CONTRIBUTING.md`:

- Use prefixes such as `feat:`, `fix:`, `refactor:`, `docs:`, `test:`, and `chore:`.
- Use `!` after the type/scope only for breaking changes, for example `feat!: ...`, and explain the break in the PR body.
- Keep the title concise (roughly 72 characters or fewer), imperative, and in English.
- Choose the type from the actual change, not from the number of commits. A branch that adds a feature and renames diagnostic IDs may be `feat!:`.
- Breaking changes include removed/renamed public API, changed diagnostic IDs that break `dotnet_diagnostic.*` configuration or suppressions, changed analyzer behavior that requires code updates, and release-visible contract changes.

## 4. Fill the PR template

Fill the body in English, preserving the template structure. Base every statement on the git diff and commit history.

### Summary

- Briefly state what changed and why.
- Group related changes into short bullets; mention the main user-visible behavior rather than listing every file.
- Mention documentation, localization, tests, and migration effects when they are notable.

### Related issues

- Extract only references actually present in commits or the branch/PR metadata, such as `Closes #123`, `Fixes #123`, or `Refs #123`.
- If there are none, write `None linked in the commits.` Do not guess issue numbers.

### Type of change

- Check only types proven by the diff. A feature PR may also check `Refactoring / tech debt` if it includes a structural/ID reorganization.
- Check `Documentation`, `Tests`, `Build / CI / release`, or `Other` only when those are substantive parts of the PR.

### Testing / verification

- Check formatting (`./eng/scripts/format.sh --verify`), unit tests (`./eng/scripts/test.sh unit`), or integration tests (`./eng/scripts/test.sh integration`) only if they were actually run in this session. Never claim a check was run because it is in CI.
- If checks were not run, leave them unchecked and list the relevant commands from `AGENTS.md`, `CONTRIBUTING.md`, and the scripts in `eng/scripts/` for the changed projects.
- Mention the tests added or updated by the diff, including special coverage such as localization, code fixes, cross-project analysis, or integration tests.
- Integration tests require Docker, a root `.env`, and the `Category=Integration` trait; say when they are not applicable or not run.
- Formatting must run as two passes; `./eng/scripts/format.sh` encapsulates both passes and stays aligned with CI and the release workflow.

### Breaking changes and public API

Inspect the diff for:

- `!` or `BREAKING CHANGE` in commit history;
- removals from `PublicAPI.Shipped.txt` or additions to `PublicAPI.Unshipped.txt`;
- renamed diagnostic IDs, changed analyzer categories/severity, or changed analyzer configuration surface;
- manual edits to `Versions.props`, `CHANGELOG.md`, or promotion of `PublicAPI.Unshipped.txt` to `Shipped`.

Describe the break concretely, including what users must change. If there are no breaking changes or public API changes, write `None`. If public API changed, state that entries were added to `PublicAPI.Unshipped.txt` and not manually promoted to `Shipped`.

### Checklist

- Check tests/docs items only when the diff contains added/updated tests or documented/examples changes.
- Check the guidelines item only after confirming the change follows `CONTRIBUTING.md`.
- Do not check items that are unverified.

### Release notes

- Summarize notable user-facing changes, including migration steps for breaking changes.
- Verify whether `Versions.props` and `CHANGELOG.md` were modified in the PR diff. Check the release-metadata item only when neither was edited manually.
- Do not hand-edit `Versions.props` or `CHANGELOG.md` as part of PR preparation.

### AI assistance

Describe the actual AI tools and scope used for the PR work, for example: `OpenCode was used to inspect the branch diff and draft this PR description.` Keep the note factual and concise.

## 5. Create or update the PR with GitHub CLI

Before using `gh`:

```bash
gh auth status
gh repo view --json defaultBranchRef,nameWithOwner
```

Check for an existing PR for the branch:

```bash
gh pr list --head <branch> --state all --json number,title,baseRefName,state,url
```

If creating a PR:

- Ensure the branch is pushed. Push only when the user asked to create the PR or explicitly approved pushing; never force-push:
  ```bash
  git push -u origin <branch>
  ```
- Write the filled body to a temporary file outside the repository, for example under the user's temp/OpenCode temp directory. Do not add the body file to the repo.
- Create the PR:
  ```bash
  gh pr create --base <base-branch> --head <branch> --title "<title>" --body-file <temp-body-file>
  ```
- Report the resulting PR URL.

If a PR already exists:

- Read its current body first (`gh pr view <number> --json body,title,baseRefName,url`) and compare it with the new draft.
- Unless the user explicitly asked to replace the whole description, preserve existing manually written details and edit only what is needed.
- Update with `gh pr edit <number> --body-file <temp-body-file>` (and `--title` only when requested or clearly needed).
- Never overwrite unrelated title/body changes blindly; if uncertain, show the proposed diff and ask.

Do not bypass checks, dismiss reviews, modify repository settings, or print tokens/secrets from authentication output.
