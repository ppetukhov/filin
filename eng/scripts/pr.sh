#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

TEMPLATE="$ROOT_DIR/.github/pull_request_template.md"

TMP_DIR=""
KEEP_TMP=false
GH_CHECKED=false
GH_OK=false

RAN_FORMAT=false
RAN_UNIT=false
RAN_INTEGRATION=false

BASE=""
MB=""
C_COMMIT_COUNT=0
C_ISSUES=""
C_BREAKING_MARKERS=""
C_BREAKING_FOOTERS=""
C_BREAKING_TYPE=""
C_BREAKING_SUBJECT=""
C_TOTAL_ADD=0
C_TOTAL_DEL=0
C_TOTAL_FILES=0
C_TEST_FILES=0
C_DOC_FILES=0
C_BUILD_FILES=0
C_TESTS_CHANGED=false
C_DOCS_CHANGED=false
C_INTEGRATION_RELEVANT=false
C_DIAGNOSTICS_CHANGED=false
C_VERSIONS_CHANGED=false
C_CHANGELOG_CHANGED=false
C_SHIPPED_CHANGED=false
C_UNSHIPPED_CHANGED=false
C_SHIPPED_ADDED=""
C_SHIPPED_REMOVED=""
C_UNSHIPPED_ADDED=""
C_UNSHIPPED_REMOVED=""
C_SHIPPED_ADDED_COUNT=0
C_SHIPPED_REMOVED_COUNT=0
C_UNSHIPPED_ADDED_COUNT=0
C_UNSHIPPED_REMOVED_COUNT=0
C_TYPE_BUG=false
C_TYPE_FEATURE=false
C_TYPE_REFACTOR=false
C_TYPE_DOCS=false
C_TYPE_TESTS=false
C_TYPE_BUILD=false
C_TYPE_OTHER=false

cleanup() {
  if [[ -n "${TMP_DIR:-}" && "${KEEP_TMP:-false}" != true ]]; then
    rm -rf "$TMP_DIR"
  fi
}
trap cleanup EXIT

usage() {
  cat <<'EOF'
Usage:
  ./eng/scripts/pr.sh context [--base <branch>] [--file <path>]
  ./eng/scripts/pr.sh draft [--out <file>] [--base <branch>] [--ran-format] [--ran-unit] [--ran-integration]
  ./eng/scripts/pr.sh validate <file> [--base <branch>] [--ran-format] [--ran-unit] [--ran-integration]
  ./eng/scripts/pr.sh validate-template <file>
  ./eng/scripts/pr.sh create <file> --title <title> [--base <branch>] [--push] [--ran-format] [--ran-unit] [--ran-integration]
  ./eng/scripts/pr.sh update <file> [--title <title>] [--pr <number>] [--ran-format] [--ran-unit] [--ran-integration]

Commands:
  context   Print compact PR facts for the branch diff, and save the full diff and commit log to temp files.
            With --file, print the diff of one changed file instead.
  draft     Generate a PR body draft from .github/pull_request_template.md and the PR facts.
  validate  Validate a filled PR body against the current template and the facts/test flags.
  validate-template
            Validate only the PR body structure against the current template (no git diff or test flags).
  create    Validate and create a pull request for the pushed branch.
  update    Validate and update the body (and optionally the title) of an existing pull request.

Test flags:
  --ran-format       Formatting verification (./eng/scripts/format.sh --verify) actually ran.
  --ran-unit         Unit tests (./eng/scripts/test.sh unit) actually ran.
  --ran-integration  Integration tests (./eng/scripts/test.sh integration) actually ran.
  Pass these flags only for checks that actually ran in the current session.
EOF
}

die_usage() {
  die "$* Run './eng/scripts/pr.sh --help' for usage."
}

ensure_tmp() {
  if [[ -z "$TMP_DIR" ]]; then
    TMP_DIR="$(mktemp -d "${TMPDIR:-/tmp}/filin-pr.XXXXXX")"
  fi
}

display_path() {
  if command -v cygpath >/dev/null 2>&1; then
    cygpath -m "$1"
  else
    printf '%s\n' "$1"
  fi
}

native_path() {
  if command -v cygpath >/dev/null 2>&1; then
    cygpath -w "$1"
  else
    printf '%s\n' "$1"
  fi
}

github_base_name() {
  local base="$1"
  if [[ "$base" == origin/* ]]; then
    printf '%s\n' "${base#origin/}"
    return
  fi
  if ! git show-ref --verify --quiet "refs/heads/$base" && git show-ref --verify --quiet "refs/remotes/$base"; then
    printf '%s\n' "${base#*/}"
    return
  fi
  printf '%s\n' "$base"
}

check_gh() {
  if [[ "$GH_CHECKED" != true ]]; then
    GH_CHECKED=true
    if command -v gh >/dev/null 2>&1 && gh auth status >/dev/null 2>&1; then
      GH_OK=true
    fi
  fi
  [[ "$GH_OK" == true ]]
}

ensure_gh() {
  check_gh || die "GitHub CLI (gh) must be installed and authenticated. Run 'gh auth status'."
}

current_branch() {
  local branch
  branch="$(git branch --show-current)"
  [[ -n "$branch" ]] || die "The repository is in detached HEAD state; check out a branch first."
  printf '%s\n' "$branch"
}

resolve_base() {
  local requested="$1"
  local branch pr_base
  if [[ -n "$requested" ]]; then
    printf '%s\n' "$requested"
    return
  fi
  branch="$(git branch --show-current || true)"
  if [[ -n "$branch" ]] && check_gh; then
    pr_base="$(gh pr list --head "$branch" --state all --limit 1 --json baseRefName --jq '.[0].baseRefName // ""' 2>/dev/null | tr -d '\r\n' || true)"
    if [[ -n "$pr_base" ]]; then
      printf '%s\n' "$pr_base"
      return
    fi
  fi
  printf 'main\n'
}

count_nonempty() {
  printf '%s\n' "$1" | awk 'NF { n++ } END { print n + 0 }'
}

strip_conventional_prefix() {
  printf '%s\n' "$1" | sed -E 's/^[A-Za-z]+(\([^)]*\))?!?:[[:space:]]*//'
}

clean_subject() {
  printf '%s\n' "$1" | sed -E 's/^[A-Za-z]+(\([^)]*\))?!?:[[:space:]]*//; s/[[:space:]]*\(#[0-9]+\)$//'
}

commit_type() {
  local subject="$1"
  local conventional_re='^([A-Za-z]+)(\([^)]*\))?!?:'
  if [[ "$subject" =~ $conventional_re ]]; then
    printf '%s' "${BASH_REMATCH[1]}" | tr '[:upper:]' '[:lower:]'
  fi
}

join_by() {
  local sep="$1"
  shift
  local out="" first=true item
  for item in "$@"; do
    if [[ "$first" == true ]]; then
      out="$item"
      first=false
    else
      out+="$sep$item"
    fi
  done
  printf '%s' "$out"
}

warn_title() {
  local title="$1"
  local conventional_title_re='^[a-z]+(\([^)]+\))?!?:[[:space:]]+.+'
  if [[ ! "$title" =~ $conventional_title_re ]]; then
    printf 'warning: title does not start with a Conventional Commit prefix (type: ...).\n' >&2
  fi
  if (( ${#title} > 72 )); then
    printf 'warning: title is %d characters; keep it around 72 characters or fewer.\n' "${#title}" >&2
  fi
}

analyze() {
  local requested_base="$1"
  ensure_tmp

  BASE="$(resolve_base "$requested_base")"
  if ! git rev-parse --verify --quiet "${BASE}^{commit}" >/dev/null; then
    die "Base ref '$BASE' not found. Fetch it or pass --base <branch>."
  fi
  if ! MB="$(git merge-base "$BASE" HEAD)"; then
    die "Could not find a merge base between '$BASE' and HEAD."
  fi

  C_COMMIT_COUNT="$(git rev-list --count "$MB..HEAD")"
  if (( C_COMMIT_COUNT == 0 )); then
    die "No commits between '$BASE' and HEAD. Commit the changes before describing the PR."
  fi

  git log --reverse --format='%h%x09%s' "$MB..HEAD" > "$TMP_DIR/commit-list.tsv"
  git log --reverse --format='__COMMIT__ %h %s%n%b' "$MB..HEAD" > "$TMP_DIR/commits.txt"
  git diff --numstat --no-renames "$MB" HEAD > "$TMP_DIR/numstat.txt"
  git diff --name-only --no-renames "$MB" HEAD > "$TMP_DIR/paths.txt"

  if [[ -n "$(git status --porcelain)" ]]; then
    printf 'warning: uncommitted changes are excluded from the PR diff; commit them or confirm they are not part of this PR.\n' >&2
  fi

  if [[ "$BASE" != origin/* ]]; then
    local remote_ref="origin/$BASE"
    if git rev-parse --verify --quiet "refs/remotes/${remote_ref}^{commit}" >/dev/null; then
      local behind
      behind="$(git rev-list --count "$BASE..$remote_ref" 2>/dev/null || true)"
      if [[ -n "$behind" ]] && (( behind > 0 )); then
        printf 'warning: %s is ahead of %s by %d commit(s); update %s or pass --base %s.\n' \
          "$remote_ref" "$BASE" "$behind" "$BASE" "$remote_ref" >&2
      fi
    fi
  fi

  local total_line
  total_line="$(awk -F '\t' '$1 ~ /^[0-9]+$/ { a += $1 } $2 ~ /^[0-9]+$/ { d += $2 } END { print a + 0, d + 0 }' "$TMP_DIR/numstat.txt")"
  C_TOTAL_ADD="${total_line%% *}"
  C_TOTAL_DEL="${total_line#* }"
  C_TOTAL_FILES="$(wc -l < "$TMP_DIR/paths.txt" | tr -d '[:space:]')"

  C_ISSUES="$(grep -Eio '(close[sd]?|fix(e[sd])?|resolve[sd]?|refs?|references?)[[:space:]]+#[0-9]+' "$TMP_DIR/commits.txt" \
    | awk '{ key = tolower($0); gsub(/[[:space:]]+/, " ", key); if (!(key in seen)) { seen[key] = 1; print $0 } }' || true)"
  C_ISSUES="${C_ISSUES%$'\r'}"

  C_BREAKING_FOOTERS="$(grep -E '^BREAKING[ -]CHANGE:' "$TMP_DIR/commits.txt" || true)"

  local hash subject prefix type
  while IFS=$'\t' read -r hash subject; do
    [[ -n "$subject" ]] || continue

    type="$(commit_type "$subject")"
    case "$type" in
      fix) C_TYPE_BUG=true ;;
      feat|perf) C_TYPE_FEATURE=true ;;
      refactor) C_TYPE_REFACTOR=true ;;
      docs) C_TYPE_DOCS=true ;;
      test) C_TYPE_TESTS=true ;;
      build|ci) C_TYPE_BUILD=true ;;
    esac

    if [[ "$subject" == *:* ]]; then
      prefix="${subject%%:*}"
      if [[ "$prefix" == *"!" ]]; then
        C_BREAKING_MARKERS+="- ${subject} (${hash})"$'\n'
        if [[ -z "$C_BREAKING_SUBJECT" ]]; then
          C_BREAKING_SUBJECT="$subject"
        fi
        if [[ -z "$C_BREAKING_TYPE" ]]; then
          local breaking_type="${prefix%%(*}"
          breaking_type="${breaking_type%!}"
          breaking_type="$(printf '%s' "$breaking_type" | tr '[:upper:]' '[:lower:]')"
          case "$breaking_type" in
            feat|fix|refactor|docs|test|build|ci|chore|perf|style|revert)
              C_BREAKING_TYPE="$breaking_type"
              ;;
          esac
        fi
      fi
    fi
  done < "$TMP_DIR/commit-list.tsv"

  C_BREAKING_MARKERS="${C_BREAKING_MARKERS%$'\n'}"
  C_BREAKING_FOOTERS="${C_BREAKING_FOOTERS%$'\n'}"

  local path
  while IFS= read -r path; do
    [[ -n "$path" ]] || continue

    case "$path" in
      */tests/*|tests/*|*Tests.cs|*Test.cs|*Tests.csproj|playground/Playground.Web.Tests/*)
        C_TEST_FILES=$((C_TEST_FILES + 1))
        C_TESTS_CHANGED=true
        ;;
    esac

    if [[ "$path" == *.md || "$path" == docs/* || "$path" == samples/* ]]; then
      case "$path" in
        CHANGELOG.md|.github/*) ;;
        *)
          C_DOC_FILES=$((C_DOC_FILES + 1))
          C_DOCS_CHANGED=true
          ;;
      esac
    fi

    case "$path" in
      .github/*|eng/*|Directory.Build.props|Directory.Build.targets|Directory.Packages.props|global.json|*.slnx|NuGet.config|.dockerignore|build.sh|build.cmd)
        C_BUILD_FILES=$((C_BUILD_FILES + 1))
        ;;
    esac

    case "$path" in
      */PublicAPI.Shipped.txt|PublicAPI.Shipped.txt)
        C_SHIPPED_CHANGED=true
        ;;
      */PublicAPI.Unshipped.txt|PublicAPI.Unshipped.txt)
        C_UNSHIPPED_CHANGED=true
        ;;
    esac

    case "$path" in
      *IntegrationTests*|playground/Playground.Web.Tests/*|src/Filin.EventStore.Postgres/*|src/Filin.ProjectionStore.AdoNet/*|postgres/*|eng/docker/*|playground/Playground.Web/*)
        C_INTEGRATION_RELEVANT=true
        ;;
    esac

    case "$path" in
      src/Filin.Abstractions/gen/Filin.Generators/*)
        case "$path" in
          *DiagnosticDescriptors*|*AnalyzerReleases*|*.resx)
            C_DIAGNOSTICS_CHANGED=true
            ;;
        esac
        ;;
    esac
  done < "$TMP_DIR/paths.txt"

  if grep -qE '(^|/)Versions\.props$' "$TMP_DIR/paths.txt"; then
    C_VERSIONS_CHANGED=true
  fi
  if grep -qE '(^|/)CHANGELOG\.md$' "$TMP_DIR/paths.txt"; then
    C_CHANGELOG_CHANGED=true
  fi

  if (( C_TEST_FILES > 0 )); then
    C_TYPE_TESTS=true
  fi
  if (( C_DOC_FILES > 0 )); then
    C_TYPE_DOCS=true
  fi
  if (( C_BUILD_FILES > 0 )); then
    C_TYPE_BUILD=true
  fi
  if [[ "$C_TYPE_BUG" != true && "$C_TYPE_FEATURE" != true && "$C_TYPE_REFACTOR" != true \
    && "$C_TYPE_DOCS" != true && "$C_TYPE_TESTS" != true && "$C_TYPE_BUILD" != true ]]; then
    C_TYPE_OTHER=true
  fi

  if [[ "$C_SHIPPED_CHANGED" == true ]]; then
    C_SHIPPED_ADDED="$(git diff --unified=0 "$MB" HEAD -- '*PublicAPI.Shipped.txt' \
      | awk '/^\+[^+]/ { s = $0; sub(/^\+/, "", s); sub(/\r$/, "", s); print s }' || true)"
    C_SHIPPED_REMOVED="$(git diff --unified=0 "$MB" HEAD -- '*PublicAPI.Shipped.txt' \
      | awk '/^-[^-]/ { s = $0; sub(/^-/, "", s); sub(/\r$/, "", s); print s }' || true)"
  fi
  if [[ "$C_UNSHIPPED_CHANGED" == true ]]; then
    C_UNSHIPPED_ADDED="$(git diff --unified=0 "$MB" HEAD -- '*PublicAPI.Unshipped.txt' \
      | awk '/^\+[^+]/ { s = $0; sub(/^\+/, "", s); sub(/\r$/, "", s); print s }' || true)"
    C_UNSHIPPED_REMOVED="$(git diff --unified=0 "$MB" HEAD -- '*PublicAPI.Unshipped.txt' \
      | awk '/^-[^-]/ { s = $0; sub(/^-/, "", s); sub(/\r$/, "", s); print s }' || true)"
  fi

  C_SHIPPED_ADDED_COUNT="$(count_nonempty "$C_SHIPPED_ADDED")"
  C_SHIPPED_REMOVED_COUNT="$(count_nonempty "$C_SHIPPED_REMOVED")"
  C_UNSHIPPED_ADDED_COUNT="$(count_nonempty "$C_UNSHIPPED_ADDED")"
  C_UNSHIPPED_REMOVED_COUNT="$(count_nonempty "$C_UNSHIPPED_REMOVED")"
}

make_summary() {
  local hash subject cleaned shown=0
  while IFS=$'\t' read -r hash subject; do
    (( shown < 20 )) || break
    cleaned="$(clean_subject "$subject")"
    [[ -n "$cleaned" ]] || cleaned="$subject"
    printf -- '- %s\n' "$cleaned"
    shown=$((shown + 1))
  done < "$TMP_DIR/commit-list.tsv"
  if (( C_COMMIT_COUNT > shown )); then
    printf -- '- ... and %d more commit(s) (see context)\n' "$((C_COMMIT_COUNT - shown))"
  fi
}

make_issues_content() {
  if [[ -n "$C_ISSUES" ]]; then
    printf '%s\n' "$C_ISSUES"
  else
    printf 'None linked in the commits.\n'
  fi
}

make_testing_content() {
  local ran_any=false
  local names=()
  if [[ "$RAN_FORMAT" == true ]]; then
    names+=("formatting (\`./eng/scripts/format.sh --verify\`)")
    ran_any=true
  fi
  if [[ "$RAN_UNIT" == true ]]; then
    names+=("unit tests (\`./eng/scripts/test.sh unit\`)")
    ran_any=true
  fi
  if [[ "$RAN_INTEGRATION" == true ]]; then
    names+=("integration tests (\`./eng/scripts/test.sh integration\`)")
    ran_any=true
  fi

  if [[ "$ran_any" == true ]]; then
    printf 'Checks run in this session: %s.\n' "$(join_by ', ' "${names[@]}")"
  else
    printf 'No checks were run in this session.\n'
    local cmds=("\`./eng/scripts/format.sh --verify\`" "\`./eng/scripts/test.sh unit\`")
    if (( C_DOC_FILES > 0 )); then
      cmds+=("\`./eng/scripts/check-docs.sh\`")
    fi
    if [[ "$C_INTEGRATION_RELEVANT" == true ]]; then
      cmds+=("\`./eng/scripts/test.sh integration\` (requires Docker and a root \`.env\`)")
    fi
    printf 'Relevant commands: %s.\n' "$(join_by ', ' "${cmds[@]}")"
  fi

  if [[ "$ran_any" == true && "$RAN_INTEGRATION" != true && "$C_INTEGRATION_RELEVANT" == true ]]; then
    printf 'Integration tests require Docker and a root `.env` and were not run.\n'
  fi
  if (( C_TEST_FILES > 0 )); then
    printf 'Tests added or updated: %d test file(s).\n' "$C_TEST_FILES"
  fi
}

make_breaking_content() {
  local breaking=false
  local has_notes=false
  if [[ -n "$C_BREAKING_MARKERS" || -n "$C_BREAKING_FOOTERS" ]] || (( C_SHIPPED_REMOVED_COUNT > 0 )); then
    breaking=true
  fi
  if [[ -n "$C_SHIPPED_ADDED" || -n "$C_UNSHIPPED_ADDED" || -n "$C_UNSHIPPED_REMOVED" || "$C_DIAGNOSTICS_CHANGED" == true ]]; then
    has_notes=true
  fi

  if [[ "$breaking" == false && "$has_notes" == false ]]; then
    printf 'None\n'
    return
  fi

  if [[ "$breaking" == false && "$C_SHIPPED_ADDED_COUNT" -eq 0 && "$C_UNSHIPPED_REMOVED_COUNT" -eq 0 \
    && "$C_UNSHIPPED_ADDED_COUNT" -gt 0 && "$C_DIAGNOSTICS_CHANGED" != true ]]; then
    printf 'None. Public API additions were recorded in `PublicAPI.Unshipped.txt` and were not promoted to `Shipped`.\n'
    return
  fi

  local lines=()
  local line count
  if [[ "$breaking" == true ]]; then
    lines+=("Breaking changes:")
    if [[ -n "$C_BREAKING_MARKERS" ]]; then
      while IFS= read -r line; do
        [[ -n "$line" ]] && lines+=("$line")
      done <<< "$C_BREAKING_MARKERS"
    fi
    if [[ -n "$C_BREAKING_FOOTERS" ]]; then
      while IFS= read -r line; do
        [[ -n "$line" ]] && lines+=("- $line")
      done <<< "$C_BREAKING_FOOTERS"
    fi
    if (( C_SHIPPED_REMOVED_COUNT > 0 )); then
      lines+=("Removed public API entries from \`PublicAPI.Shipped.txt\`:")
      count=0
      while IFS= read -r line; do
        [[ -n "$line" ]] || continue
        count=$((count + 1))
        if (( count <= 10 )); then
          lines+=("- \`$line\`")
        elif (( count == 11 )); then
          lines+=("- ... and $((C_SHIPPED_REMOVED_COUNT - 10)) more entries in \`PublicAPI.Shipped.txt\`")
        fi
      done <<< "$C_SHIPPED_REMOVED"
    fi
  fi

  if (( C_SHIPPED_ADDED_COUNT > 0 )); then
    lines+=("Review required: entries were added to \`PublicAPI.Shipped.txt\`; do not promote \`PublicAPI.Unshipped.txt\` to \`Shipped\` manually.")
  fi
  if (( C_UNSHIPPED_REMOVED_COUNT > 0 )); then
    lines+=("Entries were removed from \`PublicAPI.Unshipped.txt\`.")
  fi
  if (( C_UNSHIPPED_ADDED_COUNT > 0 )); then
    lines+=("Public API additions were recorded in \`PublicAPI.Unshipped.txt\` and were not promoted to \`Shipped\`.")
  fi
  if [[ "$C_DIAGNOSTICS_CHANGED" == true ]]; then
    lines+=("Review required: analyzer diagnostic definitions or resources changed; document any changed diagnostic IDs or severities that break existing configuration and suppressions.")
  fi

  local i
  for ((i = 0; i < ${#lines[@]}; i++)); do
    printf '%s\n' "${lines[$i]}"
  done
}

make_release_notes_content() {
  local hash subject type cleaned shown=0 matched=0 user_facing
  while IFS=$'\t' read -r hash subject; do
    user_facing=false
    type="$(commit_type "$subject")"
    case "$type" in
      feat|fix|perf|revert) user_facing=true ;;
    esac
    if [[ "$subject" == *:* ]]; then
      local prefix="${subject%%:*}"
      if [[ "$prefix" == *"!" ]]; then
        user_facing=true
      fi
    fi
    if [[ "$user_facing" == true ]]; then
      matched=$((matched + 1))
      if (( shown < 20 )); then
        cleaned="$(clean_subject "$subject")"
        [[ -n "$cleaned" ]] || cleaned="$subject"
        printf -- '- %s\n' "$cleaned"
        shown=$((shown + 1))
      fi
    fi
  done < "$TMP_DIR/commit-list.tsv"

  if (( shown == 0 )); then
    printf 'No notable user-facing changes.\n'
  elif (( matched > shown )); then
    printf -- '- ... and %d more user-facing commit(s) (see context)\n' "$((matched - shown))"
  fi

  if [[ -n "$C_BREAKING_MARKERS" || -n "$C_BREAKING_FOOTERS" ]] || (( C_SHIPPED_REMOVED_COUNT > 0 )); then
    printf 'Breaking changes are described in the Breaking changes and public API section.\n'
  fi

  if [[ "$C_VERSIONS_CHANGED" == true || "$C_CHANGELOG_CHANGED" == true ]]; then
    local modified=""
    if [[ "$C_VERSIONS_CHANGED" == true ]]; then
      modified="eng/Versions.props"
    fi
    if [[ "$C_CHANGELOG_CHANGED" == true ]]; then
      modified+="${modified:+, }CHANGELOG.md"
    fi
    printf 'Release metadata files modified in this PR: %s (managed by the release pipeline).\n' "$modified"
  fi
}

make_ai_content() {
  printf 'TODO(AI assistance): replace with the actual AI tools and scope used for this PR, or write "None".\n'
}

suggest_title() {
  local breaking=false
  if [[ -n "$C_BREAKING_MARKERS" || -n "$C_BREAKING_FOOTERS" ]] || (( C_SHIPPED_REMOVED_COUNT > 0 )); then
    breaking=true
  fi

  local primary_type="" primary_rank=0
  local hash subject subject_type rank
  while IFS=$'\t' read -r hash subject; do
    subject_type="$(commit_type "$subject")"
    rank=0
    case "$subject_type" in
      feat) rank=9 ;;
      fix) rank=8 ;;
      perf) rank=7 ;;
      refactor) rank=6 ;;
      docs) rank=5 ;;
      test) rank=4 ;;
      build|ci) rank=3 ;;
      chore) rank=2 ;;
      revert|style) rank=1 ;;
    esac
    if (( rank > primary_rank )); then
      primary_rank=$rank
      primary_type="$subject_type"
    fi
  done < "$TMP_DIR/commit-list.tsv"

  local type=""
  if [[ "$breaking" == true && -n "$C_BREAKING_TYPE" ]]; then
    type="$C_BREAKING_TYPE"
  elif [[ -n "$primary_type" ]]; then
    type="$primary_type"
  fi
  if [[ -z "$type" ]]; then
    if [[ "$C_TYPE_BUG" == true ]]; then
      type="fix"
    elif [[ "$C_TYPE_FEATURE" == true ]]; then
      type="feat"
    elif [[ "$C_TYPE_REFACTOR" == true ]]; then
      type="refactor"
    elif [[ "$C_TYPE_DOCS" == true ]]; then
      type="docs"
    elif [[ "$C_TYPE_TESTS" == true ]]; then
      type="test"
    elif [[ "$C_TYPE_BUILD" == true ]]; then
      type="chore"
    else
      type="chore"
    fi
  fi

  local bang=""
  if [[ "$breaking" == true ]]; then
    bang="!"
  fi

  local chosen=""
  if [[ "$breaking" == true && -n "$C_BREAKING_SUBJECT" ]]; then
    chosen="$C_BREAKING_SUBJECT"
  fi
  if [[ -z "$chosen" ]]; then
    while IFS=$'\t' read -r hash subject; do
      subject_type="$(commit_type "$subject")"
      if [[ "$subject_type" == "$type" ]]; then
        chosen="$subject"
        break
      fi
    done < "$TMP_DIR/commit-list.tsv"
  fi
  if [[ -z "$chosen" ]]; then
    chosen="$(head -n 1 "$TMP_DIR/commit-list.tsv" | cut -f 2-)"
  fi
  local cleaned
  cleaned="$(clean_subject "$chosen")"
  [[ -n "$cleaned" ]] || cleaned="$chosen"

  printf 'Suggested prefix: %s%s:\n' "$type" "$bang"
  printf 'Candidate title: %s%s: %s\n' "$type" "$bang" "$cleaned"
}

cmd_context() {
  local base_arg="" file_arg=""
  while (( $# > 0 )); do
    case "$1" in
      --base)
        (( $# >= 2 )) || die_usage "--base requires a value."
        base_arg="$2"
        shift 2
        ;;
      --file)
        (( $# >= 2 )) || die_usage "--file requires a path."
        file_arg="$2"
        shift 2
        ;;
      -h|--help)
        usage
        exit 0
        ;;
      *)
        die_usage "Unknown context argument '$1'."
        ;;
    esac
  done

  if [[ -n "$file_arg" ]]; then
    analyze "$base_arg"
    if git diff --quiet "$MB" HEAD -- "$file_arg"; then
      printf 'No changes in %s between %s and HEAD.\n' "$file_arg" "$BASE" >&2
    else
      git diff "$MB" HEAD -- "$file_arg"
    fi
    return
  fi

  KEEP_TMP=true
  analyze "$base_arg"
  git diff "$MB" HEAD > "$TMP_DIR/pr.diff"

  local branch worktree_status uncommitted_count
  branch="$(git branch --show-current || true)"
  worktree_status="$(git status --porcelain | awk 'END { print NR }')"
  uncommitted_count="$worktree_status"

  printf '=== Repository ===\n'
  printf 'Branch: %s\n' "${branch:-(detached)}"
  printf 'Base: %s (merge base %s)\n' "$BASE" "$(git rev-parse --short "$MB")"
  printf 'Commits: %d\n' "$C_COMMIT_COUNT"
  if (( uncommitted_count > 0 )); then
    printf 'Worktree: %d uncommitted path(s) excluded from the PR diff\n' "$uncommitted_count"
  else
    printf 'Worktree: clean\n'
  fi

  if check_gh && [[ -n "$branch" ]]; then
    local pr_list open_num first_num body_num
    pr_list="$(gh pr list --head "$branch" --state all --limit 10 \
      --json number,state,baseRefName,url,title \
      --jq '.[] | [.number, .state, .baseRefName, .url, .title] | @tsv' 2>/dev/null || true)"
    if [[ -n "$pr_list" ]]; then
      printf 'Existing PR(s):\n'
      local num state base url title
      while IFS=$'\t' read -r num state base url title; do
        [[ -n "$num" ]] || continue
        printf -- '- #%s [%s] base=%s %s - %s\n' "$num" "$state" "$base" "$url" "$title"
      done <<< "$pr_list"
      first_num="$(printf '%s\n' "$pr_list" | head -n 1 | cut -f 1)"
      open_num="$(printf '%s\n' "$pr_list" | awk -F '\t' '$2 == "OPEN" { print $1; exit }')"
      body_num="${open_num:-$first_num}"
      if gh pr view "$body_num" --json body --jq .body > "$TMP_DIR/existing-pr-body.md" 2>/dev/null; then
        printf 'Existing PR body saved: %s\n' "$(display_path "$TMP_DIR/existing-pr-body.md")"
      else
        rm -f "$TMP_DIR/existing-pr-body.md"
      fi
    else
      printf 'Existing PR: none\n'
    fi
  else
    printf 'Existing PR: unavailable (gh CLI missing or not authenticated; base defaults to main)\n'
  fi

  printf '\n=== Commits ===\n'
  awk -F '\t' 'NR <= 60 { print $1 " " $2 }' "$TMP_DIR/commit-list.tsv"
  if (( C_COMMIT_COUNT > 60 )); then
    printf '... and %d more commit(s) (full log: %s)\n' "$((C_COMMIT_COUNT - 60))" "$(display_path "$TMP_DIR/commits.txt")"
  fi

  printf '\n=== Breaking markers ===\n'
  if [[ -z "$C_BREAKING_MARKERS" && -z "$C_BREAKING_FOOTERS" ]]; then
    printf 'None\n'
  else
    if [[ -n "$C_BREAKING_MARKERS" ]]; then
      printf '%s\n' "$C_BREAKING_MARKERS"
    fi
    if [[ -n "$C_BREAKING_FOOTERS" ]]; then
      printf '%s\n' "$C_BREAKING_FOOTERS" | sed 's/^/- /'
    fi
  fi

  printf '\n=== Issue references ===\n'
  if [[ -n "$C_ISSUES" ]]; then
    printf '%s\n' "$C_ISSUES"
  else
    printf '(none)\n'
  fi

  printf '\n=== Changed files (%d files, +%s/-%s) ===\n' "$C_TOTAL_FILES" "$C_TOTAL_ADD" "$C_TOTAL_DEL"
  awk -F '\t' 'NR <= 150 { printf "+%s/-%s %s\n", $1, $2, $3 }' "$TMP_DIR/numstat.txt"
  if (( C_TOTAL_FILES > 150 )); then
    printf '... and %d more file(s) (full list: %s)\n' "$((C_TOTAL_FILES - 150))" "$(display_path "$TMP_DIR/paths.txt")"
  fi

  printf '\n=== Release / public API facts ===\n'
  printf 'PublicAPI.Shipped.txt: %d added, %d removed\n' "$C_SHIPPED_ADDED_COUNT" "$C_SHIPPED_REMOVED_COUNT"
  printf 'PublicAPI.Unshipped.txt: %d added, %d removed\n' "$C_UNSHIPPED_ADDED_COUNT" "$C_UNSHIPPED_REMOVED_COUNT"
  if (( C_SHIPPED_REMOVED_COUNT > 0 )); then
    printf 'Removed Shipped entries (first 10):\n'
    printf '%s\n' "$C_SHIPPED_REMOVED" | awk 'NF { n++; if (n <= 10) print "- " $0 }'
  fi
  if (( C_SHIPPED_ADDED_COUNT > 0 )); then
    printf 'Added Shipped entries (first 10):\n'
    printf '%s\n' "$C_SHIPPED_ADDED" | awk 'NF { n++; if (n <= 10) print "- " $0 }'
  fi
  local versions_yes_no="no" changelog_yes_no="no" diag_yes_no="no" integration_yes_no="no"
  if [[ "$C_VERSIONS_CHANGED" == true ]]; then versions_yes_no="yes"; fi
  if [[ "$C_CHANGELOG_CHANGED" == true ]]; then changelog_yes_no="yes"; fi
  if [[ "$C_DIAGNOSTICS_CHANGED" == true ]]; then diag_yes_no="yes"; fi
  if [[ "$C_INTEGRATION_RELEVANT" == true ]]; then integration_yes_no="yes"; fi
  printf 'eng/Versions.props modified: %s\n' "$versions_yes_no"
  printf 'CHANGELOG.md modified: %s\n' "$changelog_yes_no"
  printf 'Analyzer diagnostic definitions/resources changed: %s\n' "$diag_yes_no"
  printf 'Test files changed: %d\n' "$C_TEST_FILES"
  printf 'Docs/examples files changed: %d\n' "$C_DOC_FILES"
  printf 'Integration tests relevant: %s\n' "$integration_yes_no"

  printf '\n=== Suggested PR title ===\n'
  suggest_title

  printf '\n=== Saved context files ===\n'
  printf 'Full diff: %s\n' "$(display_path "$TMP_DIR/pr.diff")"
  printf 'Commit messages: %s\n' "$(display_path "$TMP_DIR/commits.txt")"
  printf 'Changed files: %s\n' "$(display_path "$TMP_DIR/paths.txt")"
}

cmd_draft() {
  local out_arg="" base_arg=""
  RAN_FORMAT=false
  RAN_UNIT=false
  RAN_INTEGRATION=false
  while (( $# > 0 )); do
    case "$1" in
      --out)
        (( $# >= 2 )) || die_usage "--out requires a file path."
        out_arg="$2"
        shift 2
        ;;
      --base)
        (( $# >= 2 )) || die_usage "--base requires a value."
        base_arg="$2"
        shift 2
        ;;
      --ran-format)
        RAN_FORMAT=true
        shift
        ;;
      --ran-unit)
        RAN_UNIT=true
        shift
        ;;
      --ran-integration)
        RAN_INTEGRATION=true
        shift
        ;;
      -h|--help)
        usage
        exit 0
        ;;
      *)
        die_usage "Unknown draft argument '$1'."
        ;;
    esac
  done

  [[ -f "$TEMPLATE" ]] || die "PR template not found at '$TEMPLATE'."
  analyze "$base_arg"

  local summary_content issues_content testing_content breaking_content release_notes_content ai_content
  summary_content="$(make_summary)"
  issues_content="$(make_issues_content)"
  testing_content="$(make_testing_content)"
  breaking_content="$(make_breaking_content)"
  release_notes_content="$(make_release_notes_content)"
  ai_content="$(make_ai_content)"

  local draft="$TMP_DIR/draft.md"
  local line section="" trimmed prefix label checked
  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"

    if [[ "$line" =~ ^#+[[:space:]]+ ]]; then
      section="$(printf '%s' "$line" | sed -E 's/^#+[[:space:]]+//')"
      printf '%s\n' "$line"
      continue
    fi

    trimmed="${line#"${line%%[![:space:]]*}"}"
    if [[ "$trimmed" == "<!--"* && "$trimmed" == *"-->" ]]; then
      case "$section" in
        "Summary")
          printf '%s\n' "$summary_content"
          ;;
        "Related issues")
          printf '%s\n' "$issues_content"
          ;;
        "Testing / verification")
          printf '%s\n' "$testing_content"
          ;;
        "Breaking changes and public API")
          printf '%s\n' "$breaking_content"
          ;;
        "Release notes")
          printf '%s\n' "$release_notes_content"
          ;;
        "AI assistance")
          printf '%s\n' "$ai_content"
          ;;
        *)
          printf 'TODO(template): fill this section.\n'
          ;;
      esac
      continue
    fi

    if [[ "$line" =~ ^([[:space:]]*[-*][[:space:]]+)\[[[:space:]]\][[:space:]]+(.*)$ ]]; then
      prefix="${BASH_REMATCH[1]}"
      label="${BASH_REMATCH[2]}"
      checked=false
      case "$section" in
        "Type of change")
          case "$label" in
            "Bug fix"*) checked="$C_TYPE_BUG" ;;
            "Feature"*) checked="$C_TYPE_FEATURE" ;;
            "Refactoring"*|"Tech debt"*) checked="$C_TYPE_REFACTOR" ;;
            "Documentation"*) checked="$C_TYPE_DOCS" ;;
            "Tests"*) checked="$C_TYPE_TESTS" ;;
            "Build / CI / release"*) checked="$C_TYPE_BUILD" ;;
            "Other"*) checked="$C_TYPE_OTHER" ;;
          esac
          ;;
        "Testing / verification")
          case "$label" in
            "Formatting verified"*) checked="$RAN_FORMAT" ;;
            "Unit tests"*) checked="$RAN_UNIT" ;;
            "Integration tests / playground"*) checked="$RAN_INTEGRATION" ;;
          esac
          ;;
        "Checklist")
          case "$label" in
            "Tests were added or updated"*)
              if (( C_TEST_FILES > 0 )); then checked=true; fi
              ;;
            "Documentation and examples were updated"*)
              if (( C_DOC_FILES > 0 )); then checked=true; fi
              ;;
          esac
          ;;
        "Release notes")
          case "$label" in
            "I did not edit"*)
              if [[ "$C_VERSIONS_CHANGED" != true && "$C_CHANGELOG_CHANGED" != true ]]; then
                checked=true
              fi
              ;;
          esac
          ;;
      esac

      if [[ "$checked" == true ]]; then
        printf '%s[x] %s\n' "$prefix" "$label"
      else
        printf '%s[ ] %s\n' "$prefix" "$label"
      fi
      continue
    fi

    printf '%s\n' "$line"
  done < "$TEMPLATE" > "$draft"

  if [[ -n "$out_arg" ]]; then
    mkdir -p "$(dirname -- "$out_arg")"
    cp "$draft" "$out_arg"
    printf 'Wrote PR body draft: %s\n' "$(display_path "$out_arg")"
  else
    cat "$draft"
  fi
}

TEMPLATE_ERRORS=()

print_validation_errors() {
  local error
  for error in "$@"; do
    printf 'error: %s\n' "$error" >&2
  done
}

collect_body_template_errors() {
  local body="$1"

  [[ -f "$body" ]] || die "Body file '$body' not found."
  [[ -f "$TEMPLATE" ]] || die "PR template not found at '$TEMPLATE'."

  ensure_tmp
  TEMPLATE_ERRORS=()

  local line

  if ! grep -qE '^#{1,6}[[:space:]]' "$body"; then
    TEMPLATE_ERRORS+=("Body has no Markdown headings matching .github/pull_request_template.md.")
  fi

  grep -E '^#{1,6}[[:space:]]' "$TEMPLATE" | tr -d '\r' > "$TMP_DIR/template-headings.txt" || true
  grep -E '^#{1,6}[[:space:]]' "$body" | tr -d '\r' > "$TMP_DIR/body-headings.txt" || true
  if ! cmp -s "$TMP_DIR/template-headings.txt" "$TMP_DIR/body-headings.txt"; then
    TEMPLATE_ERRORS+=("Section headings/order do not match .github/pull_request_template.md.")
  fi

  grep -E '^[[:space:]]*[-*][[:space:]]+\[[ xX]\][[:space:]]+' "$TEMPLATE" \
    | sed -E 's/^([[:space:]]*[-*][[:space:]]+)\[[ xX]\]([[:space:]]+)/\1[ ]\2/' \
    | tr -d '\r' > "$TMP_DIR/template-checkboxes.txt" || true
  grep -E '^[[:space:]]*[-*][[:space:]]+\[[ xX]\][[:space:]]+' "$body" \
    | sed -E 's/^([[:space:]]*[-*][[:space:]]+)\[[ xX]\]([[:space:]]+)/\1[ ]\2/' \
    | tr -d '\r' > "$TMP_DIR/body-checkboxes.txt" || true
  if ! cmp -s "$TMP_DIR/template-checkboxes.txt" "$TMP_DIR/body-checkboxes.txt"; then
    TEMPLATE_ERRORS+=("Checkbox items/order do not match .github/pull_request_template.md.")
  fi

  line="$(grep -nF -e '<!--' -e '-->' "$body" | head -n 1 || true)"
  if [[ -n "$line" ]]; then
    TEMPLATE_ERRORS+=("HTML comment remains in the body (line ${line%%:*}); remove template comments.")
  fi

  line="$(grep -nF 'TODO(' "$body" | head -n 1 || true)"
  if [[ -n "$line" ]]; then
    TEMPLATE_ERRORS+=("Unresolved placeholder remains in the body (line ${line%%:*}): ${line#*:}")
  fi

  if LC_ALL=C grep -q $'\r' "$body"; then
    TEMPLATE_ERRORS+=("Body contains CR characters; use LF line endings.")
  fi
  if [[ -s "$body" ]]; then
    if [[ "$(tail -c 1 "$body" | wc -l | tr -d '[:space:]')" != "1" ]]; then
      TEMPLATE_ERRORS+=("Body must end with a newline.")
    fi
  fi

  local current_section="" has_content=false empty_sections="" type_checked=false state
  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"
    if [[ "$line" =~ ^#+[[:space:]]+ ]]; then
      if [[ -n "$current_section" && "$has_content" == false ]]; then
        empty_sections+="${empty_sections:+, }$current_section"
      fi
      current_section="$(printf '%s' "$line" | sed -E 's/^#+[[:space:]]+//')"
      has_content=false
      continue
    fi
    if [[ "$line" =~ [^[:space:]] ]]; then
      has_content=true
    fi

    if [[ "$line" =~ ^[[:space:]]*[-*][[:space:]]+\[([ xX])\][[:space:]]+(.*)$ ]]; then
      state="${BASH_REMATCH[1]}"
      if [[ "$current_section" == "Type of change" && ( "$state" == "x" || "$state" == "X" ) ]]; then
        type_checked=true
      fi
    fi
  done < "$body"

  if [[ -n "$current_section" && "$has_content" == false ]]; then
    empty_sections+="${empty_sections:+, }$current_section"
  fi
  if [[ -n "$empty_sections" ]]; then
    TEMPLATE_ERRORS+=("Empty section(s): $empty_sections.")
  fi
  if [[ "$type_checked" != true ]]; then
    TEMPLATE_ERRORS+=("No 'Type of change' checkbox is checked; select at least one.")
  fi
}

validate_body_template() {
  local body="$1"

  collect_body_template_errors "$body"
  if (( ${#TEMPLATE_ERRORS[@]} > 0 )); then
    print_validation_errors "${TEMPLATE_ERRORS[@]}"
    exit 1
  fi
}

validate_body() {
  local body="$1"
  local base_requested="$2"

  collect_body_template_errors "$body"
  analyze "$base_requested"

  local errors=("${TEMPLATE_ERRORS[@]}")
  local line state label checked=false meta_changed=""

  if [[ "$C_VERSIONS_CHANGED" == true ]]; then
    meta_changed="eng/Versions.props"
  fi
  if [[ "$C_CHANGELOG_CHANGED" == true ]]; then
    meta_changed+="${meta_changed:+, }CHANGELOG.md"
  fi

  while IFS= read -r line || [[ -n "$line" ]]; do
    line="${line%$'\r'}"
    if [[ "$line" =~ ^[[:space:]]*[-*][[:space:]]+\[([ xX])\][[:space:]]+(.*)$ ]]; then
      state="${BASH_REMATCH[1]}"
      label="${BASH_REMATCH[2]}"
      checked=false
      if [[ "$state" == "x" || "$state" == "X" ]]; then
        checked=true
      fi

      case "$label" in
        "Formatting verified"*)
          if [[ "$checked" == true && "$RAN_FORMAT" != true ]]; then
            errors+=("'Formatting verified' is checked but --ran-format was not passed; pass it only if formatting actually ran, or uncheck the box.")
          elif [[ "$checked" != true && "$RAN_FORMAT" == true ]]; then
            errors+=("--ran-format was passed but 'Formatting verified' is unchecked; check it in the body.")
          fi
          ;;
        "Unit tests"*)
          if [[ "$checked" == true && "$RAN_UNIT" != true ]]; then
            errors+=("'Unit tests' is checked but --ran-unit was not passed; pass it only if unit tests actually ran, or uncheck the box.")
          elif [[ "$checked" != true && "$RAN_UNIT" == true ]]; then
            errors+=("--ran-unit was passed but 'Unit tests' is unchecked; check it in the body.")
          fi
          ;;
        "Integration tests / playground"*)
          if [[ "$checked" == true && "$RAN_INTEGRATION" != true ]]; then
            errors+=("'Integration tests / playground' is checked but --ran-integration was not passed; pass it only if integration tests actually ran, or uncheck the box.")
          elif [[ "$checked" != true && "$RAN_INTEGRATION" == true ]]; then
            errors+=("--ran-integration was passed but 'Integration tests / playground' is unchecked; check it in the body.")
          fi
          ;;
        "I did not edit"*)
          if [[ "$checked" == true && -n "$meta_changed" ]]; then
            errors+=("Release metadata checkbox is checked but $meta_changed changed in the PR diff.")
          fi
          ;;
      esac
    fi
  done < "$body"

  if (( ${#errors[@]} > 0 )); then
    print_validation_errors "${errors[@]}"
    exit 1
  fi
}

cmd_validate() {
  local body="" base_arg=""
  RAN_FORMAT=false
  RAN_UNIT=false
  RAN_INTEGRATION=false
  while (( $# > 0 )); do
    case "$1" in
      --base)
        (( $# >= 2 )) || die_usage "--base requires a value."
        base_arg="$2"
        shift 2
        ;;
      --ran-format)
        RAN_FORMAT=true
        shift
        ;;
      --ran-unit)
        RAN_UNIT=true
        shift
        ;;
      --ran-integration)
        RAN_INTEGRATION=true
        shift
        ;;
      -h|--help)
        usage
        exit 0
        ;;
      -*)
        die_usage "Unknown validate argument '$1'."
        ;;
      *)
        if [[ -z "$body" ]]; then
          body="$1"
          shift
        else
          die_usage "Unexpected argument '$1'."
        fi
        ;;
    esac
  done

  [[ -n "$body" ]] || die_usage "validate requires a body file."
  validate_body "$body" "$base_arg"
  printf 'PR body validation passed.\n'
}

cmd_validate_template() {
  local body=""
  while (( $# > 0 )); do
    case "$1" in
      -h|--help)
        usage
        exit 0
        ;;
      -*)
        die_usage "Unknown validate-template argument '$1'."
        ;;
      *)
        if [[ -z "$body" ]]; then
          body="$1"
          shift
        else
          die_usage "Unexpected argument '$1'."
        fi
        ;;
    esac
  done

  [[ -n "$body" ]] || die_usage "validate-template requires a body file."
  validate_body_template "$body"
  printf 'PR body template validation passed.\n'
}

cmd_create() {
  local body="" title="" base_arg="" push=false
  RAN_FORMAT=false
  RAN_UNIT=false
  RAN_INTEGRATION=false
  while (( $# > 0 )); do
    case "$1" in
      --title)
        (( $# >= 2 )) || die_usage "--title requires a value."
        title="$2"
        shift 2
        ;;
      --base)
        (( $# >= 2 )) || die_usage "--base requires a value."
        base_arg="$2"
        shift 2
        ;;
      --push)
        push=true
        shift
        ;;
      --ran-format)
        RAN_FORMAT=true
        shift
        ;;
      --ran-unit)
        RAN_UNIT=true
        shift
        ;;
      --ran-integration)
        RAN_INTEGRATION=true
        shift
        ;;
      -h|--help)
        usage
        exit 0
        ;;
      -*)
        die_usage "Unknown create argument '$1'."
        ;;
      *)
        if [[ -z "$body" ]]; then
          body="$1"
          shift
        else
          die_usage "Unexpected argument '$1'."
        fi
        ;;
    esac
  done

  [[ -n "$body" ]] || die_usage "create requires a body file."
  [[ -n "$title" ]] || die_usage "create requires --title."
  [[ -f "$body" ]] || die "Body file '$body' not found."

  ensure_gh
  local branch
  branch="$(current_branch)"

  local existing
  existing="$(gh pr list --head "$branch" --state open --limit 1 --json number --jq '.[0].number // ""' 2>/dev/null | tr -d '\r\n' || true)"
  if [[ -n "$existing" ]]; then
    die "An open pull request already exists for branch '$branch' (#$existing). Use 'pr.sh update <file>' to update it."
  fi

  validate_body "$body" "$base_arg"
  if [[ "$branch" == "$BASE" ]]; then
    die "Current branch '$branch' is the base branch; check out a feature branch before creating a PR."
  fi
  warn_title "$title"

  if [[ "$push" == true ]]; then
    git push -u origin "$branch"
  else
    if ! git rev-parse --abbrev-ref --symbolic-full-name '@{upstream}' >/dev/null 2>&1; then
      die "Branch '$branch' has no upstream. Push it first or pass --push."
    fi
    local ahead
    ahead="$(git rev-list --count '@{upstream}..HEAD' 2>/dev/null || true)"
    if [[ -n "$ahead" ]] && (( ahead > 0 )); then
      die "Branch '$branch' is $ahead commit(s) ahead of its upstream. Push it first or pass --push."
    fi
  fi

  local temp_body="$TMP_DIR/body.md"
  cp "$body" "$temp_body"
  local gh_body
  gh_body="$(native_path "$temp_body")"

  local gh_base
  gh_base="$(github_base_name "$BASE")"

  local url
  if ! url="$(gh pr create --base "$gh_base" --head "$branch" --title "$title" --body-file "$gh_body")"; then
    die "gh pr create failed."
  fi
  printf 'Created PR: %s\n' "$url"
}

cmd_update() {
  local body="" title="" pr_num=""
  RAN_FORMAT=false
  RAN_UNIT=false
  RAN_INTEGRATION=false
  while (( $# > 0 )); do
    case "$1" in
      --title)
        (( $# >= 2 )) || die_usage "--title requires a value."
        title="$2"
        shift 2
        ;;
      --pr)
        (( $# >= 2 )) || die_usage "--pr requires a number."
        pr_num="$2"
        shift 2
        ;;
      --ran-format)
        RAN_FORMAT=true
        shift
        ;;
      --ran-unit)
        RAN_UNIT=true
        shift
        ;;
      --ran-integration)
        RAN_INTEGRATION=true
        shift
        ;;
      -h|--help)
        usage
        exit 0
        ;;
      -*)
        die_usage "Unknown update argument '$1'."
        ;;
      *)
        if [[ -z "$body" ]]; then
          body="$1"
          shift
        else
          die_usage "Unexpected argument '$1'."
        fi
        ;;
    esac
  done

  [[ -n "$body" ]] || die_usage "update requires a body file."
  [[ -f "$body" ]] || die "Body file '$body' not found."

  ensure_gh
  local branch
  branch="$(current_branch)"

  if [[ -n "$pr_num" ]]; then
    [[ "$pr_num" =~ ^[0-9]+$ ]] || die "--pr must be a PR number."
  else
    pr_num="$(gh pr list --head "$branch" --state open --limit 1 --json number --jq '.[0].number // ""' 2>/dev/null | tr -d '\r\n' || true)"
    if [[ -z "$pr_num" ]]; then
      die "No open pull request found for branch '$branch'. Use 'pr.sh create' or pass --pr <number>."
    fi
  fi

  local pr_base
  pr_base="$(gh pr view "$pr_num" --json baseRefName --jq .baseRefName 2>/dev/null | tr -d '\r\n' || true)"
  if [[ -z "$pr_base" ]]; then
    die "Pull request #$pr_num was not found or could not be read."
  fi

  validate_body "$body" "$pr_base"
  if [[ -n "$title" ]]; then
    warn_title "$title"
  fi

  local temp_body="$TMP_DIR/body.md"
  cp "$body" "$temp_body"
  local gh_body
  gh_body="$(native_path "$temp_body")"

  local args=(pr edit "$pr_num" --body-file "$gh_body")
  if [[ -n "$title" ]]; then
    args+=(--title "$title")
  fi
  if ! gh "${args[@]}" >/dev/null; then
    die "gh pr edit failed."
  fi

  local url
  url="$(gh pr view "$pr_num" --json url --jq .url 2>/dev/null | tr -d '\r\n' || true)"
  if [[ -n "$url" ]]; then
    printf 'Updated PR: %s\n' "$url"
  else
    printf 'Updated PR #%s.\n' "$pr_num"
  fi
}

command="${1:-}"
if [[ -z "$command" || "$command" == "-h" || "$command" == "--help" ]]; then
  usage
  exit 0
fi
shift

case "$command" in
  context)
    cmd_context "$@"
    ;;
  draft)
    cmd_draft "$@"
    ;;
  validate)
    cmd_validate "$@"
    ;;
  validate-template)
    cmd_validate_template "$@"
    ;;
  create)
    cmd_create "$@"
    ;;
  update)
    cmd_update "$@"
    ;;
  *)
    die_usage "Unknown command '$command'."
    ;;
esac
