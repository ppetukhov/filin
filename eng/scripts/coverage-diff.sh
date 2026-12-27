#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/coverage-diff.sh [options]

Checks patch coverage (changed lines and branches) against the Codecov patch
threshold before opening a pull request.

By default the script:
  1. diffs the working tree against the merge base of the base branch,
  2. builds ci.slnx in Release and runs the unit tests with Cobertura coverage
     on net10.0 and net11.0 (the same reports CI uploads to Codecov),
  3. reports line and branch coverage for changed/added coverable lines, and
  4. exits non-zero when either metric is below the required threshold.

Thresholds come from the repository Codecov config (codecov.yml or .codecov.yml
in the repository root, dev/, or .github/) when present, otherwise Codecov's
default patch target of 80% is used. The threshold is the allowed leniency
(Codecov `threshold`), so required coverage is target - threshold.

Options:
  --base <branch>       Base branch/ref to diff against (default: existing PR base or main)
  --target <percent>    Override the patch target percentage (default: Codecov config or 80)
  --threshold <percent> Override the Codecov threshold leniency (default: Codecov config or 0)
  --no-run              Reuse existing Cobertura reports instead of running tests
  --no-build            Skip the Release build before running tests
  --coverage-dir <dir>  Directory containing coverage.cobertura.xml reports
                        (default: artifacts/coverage; only valid with --no-run)
  -h, --help            Show this help

Examples:
  ./eng/scripts/coverage-diff.sh
  ./eng/scripts/coverage-diff.sh --base origin/main
  ./eng/scripts/coverage-diff.sh --no-run --coverage-dir artifacts/coverage
EOF
}

TARGET_ARG=""
THRESHOLD_ARG=""
BASE_ARG=""
NO_RUN=false
NO_BUILD=false
COVERAGE_DIR=""

while (($#)); do
  case "$1" in
    --base)
      (($# >= 2)) || die "--base requires a value."
      BASE_ARG="$2"
      shift 2
      ;;
    --target)
      (($# >= 2)) || die "--target requires a value."
      TARGET_ARG="$2"
      shift 2
      ;;
    --threshold)
      (($# >= 2)) || die "--threshold requires a value."
      THRESHOLD_ARG="$2"
      shift 2
      ;;
    --no-run)
      NO_RUN=true
      shift
      ;;
    --no-build)
      NO_BUILD=true
      shift
      ;;
    --coverage-dir)
      (($# >= 2)) || die "--coverage-dir requires a path."
      COVERAGE_DIR="$2"
      shift 2
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      die "Unknown argument '$1' (try --help)."
      ;;
  esac
done

if [[ "$NO_RUN" != true && -n "$COVERAGE_DIR" ]]; then
  die "--coverage-dir can only be used together with --no-run."
fi
COVERAGE_DIR="${COVERAGE_DIR:-artifacts/coverage}"

TMP_DIR="$(mktemp -d "${TMPDIR:-/tmp}/filin-coverage-diff.XXXXXX")"
trap 'rm -rf "$TMP_DIR"' EXIT

resolve_base() {
  local requested="$1"
  local branch pr_base
  if [[ -n "$requested" ]]; then
    printf '%s\n' "$requested"
    return
  fi
  branch="$(git branch --show-current || true)"
  if [[ -n "$branch" ]] && command -v gh >/dev/null 2>&1 && gh auth status >/dev/null 2>&1; then
    pr_base="$(gh pr list --head "$branch" --state all --limit 1 --json baseRefName --jq '.[0].baseRefName // ""' 2>/dev/null | tr -d '\r\n' || true)"
    if [[ -n "$pr_base" ]]; then
      printf '%s\n' "$pr_base"
      return
    fi
  fi
  printf 'main\n'
}

validate_percent() {
  local name="$1" value="$2"
  [[ "$value" =~ ^[0-9]+([.][0-9]+)?$ ]] || die "$name must be a percentage number, got '$value'."
  awk -v v="$value" 'BEGIN { exit !(v >= 0 && v <= 100) }' || die "$name must be between 0 and 100, got '$value'."
}

BASE="$(resolve_base "$BASE_ARG")"
if ! git rev-parse --verify --quiet "${BASE}^{commit}" >/dev/null; then
  die "Base ref '$BASE' not found. Fetch it or pass --base <branch>."
fi
if ! MB="$(git merge-base "$BASE" HEAD)"; then
  die "Could not find a merge base between '$BASE' and HEAD."
fi
MB_SHORT="$(git rev-parse --short "$MB")"

# Collect added/modified lines from the merge base to the working tree.
CHANGED_LINES="$TMP_DIR/changed-lines.tsv"
: > "$CHANGED_LINES"

git -c core.quotepath=false diff --unified=0 --no-color --no-renames \
  --no-ext-diff --no-textconv "$MB" -- \
  | awk '
    /^diff --git / { in_hunk = 0; path = ""; next }
    /^\+\+\+ / && !in_hunk {
      p = substr($0, 5)
      if (p == "/dev/null") {
        path = ""
      } else {
        sub(/^b\//, "", p)
        path = p
      }
      next
    }
    /^@@ / {
      if (path != "") {
        split($0, fields, " ")
        plus = fields[3]
        sub(/^\+/, "", plus)
        if (index(plus, ",") > 0) {
          split(plus, range, ",")
          start = range[1] + 0
          count = range[2] + 0
        } else {
          start = plus + 0
          count = 1
        }
        for (i = 0; i < count; i++) {
          printf "%s\t%d\n", path, start + i
        }
      }
      in_hunk = 1
      next
    }
  ' >> "$CHANGED_LINES"

# Include untracked C# files, which are part of the working tree but not in git diff.
while IFS= read -r -d '' path; do
  [[ "$path" == *.cs ]] || continue
  awk -v p="$path" 'END { for (i = 1; i <= NR; i++) printf "%s\t%d\n", p, i }' "$path" >> "$CHANGED_LINES"
done < <(git ls-files -z --others --exclude-standard 2>/dev/null || true)

sort -u -t "$(printf '\t')" -k1,1 -k2,2n "$CHANGED_LINES" -o "$CHANGED_LINES"

mapfile -t SOURCE_FILES < <(
  cut -f1 "$CHANGED_LINES" | sort -u | awk '
    /^src\// && /\.cs$/ {
      n = split($0, parts, "/")
      is_test = 0
      for (i = 1; i <= n; i++) {
        if (parts[i] == "tests" || parts[i] == "test") is_test = 1
      }
      if (!is_test) print
    }
  '
)

# Read patch thresholds from the repository Codecov configuration when present.
CONFIG_PATH=""
for candidate in \
  codecov.yml .codecov.yml \
  dev/codecov.yml dev/.codecov.yml \
  .github/codecov.yml .github/.codecov.yml; do
  if [[ -f "$candidate" ]]; then
    CONFIG_PATH="$candidate"
    break
  fi
done

CONFIG_TARGET=""
CONFIG_THRESHOLD=""
if [[ -n "$CONFIG_PATH" ]]; then
  mapfile -t CONFIG_VALUES < <(
    awk '
      function trim(s) { gsub(/^[[:space:]]+|[[:space:]]+$/, "", s); return s }
      {
        line = $0
        sub(/\r$/, "", line)
        sub(/[[:space:]]+#.*$/, "", line)
        if (line ~ /^[[:space:]]*#/ || line ~ /^[[:space:]]*$/) next
        match(line, /^[[:space:]]*/)
        indent = RLENGTH
        content = trim(line)
        colon = index(content, ":")
        if (!colon) next
        key = trim(substr(content, 1, colon - 1))
        val = trim(substr(content, colon + 1))
        gsub(/^"|"$/, "", val)
        while (depth > 0 && indents[depth] >= indent) depth--
        if (val == "") {
          depth++
          keys[depth] = key
          indents[depth] = indent
        } else {
          path = ""
          for (i = 1; i <= depth; i++) path = path keys[i] "/"
          path = path key
          if (path == "coverage/status/patch/default/target") target = val
          else if (path == "coverage/status/patch/default/threshold") threshold = val
        }
      }
      END { print target; print threshold }
    ' "$CONFIG_PATH"
  )
  CONFIG_TARGET="${CONFIG_VALUES[0]:-}"
  CONFIG_THRESHOLD="${CONFIG_VALUES[1]:-}"
fi

TARGET="${TARGET_ARG:-${CONFIG_TARGET:-80}}"
THRESHOLD="${THRESHOLD_ARG:-${CONFIG_THRESHOLD:-0}}"
TARGET="${TARGET%%%}"
THRESHOLD="${THRESHOLD%%%}"
TARGET="$(printf '%s' "$TARGET" | sed -E 's/^[[:space:]]+|[[:space:]]+$//g')"
THRESHOLD="$(printf '%s' "$THRESHOLD" | sed -E 's/^[[:space:]]+|[[:space:]]+$//g')"

TARGET_SOURCE="Codecov default patch target"
THRESHOLD_SOURCE="default"
if [[ -n "$TARGET_ARG" ]]; then
  TARGET_SOURCE="CLI --target"
elif [[ -n "$CONFIG_TARGET" && "$CONFIG_TARGET" != "auto" ]]; then
  TARGET_SOURCE="$CONFIG_PATH"
fi
if [[ -n "$THRESHOLD_ARG" ]]; then
  THRESHOLD_SOURCE="CLI --threshold"
elif [[ -n "$CONFIG_THRESHOLD" ]]; then
  THRESHOLD_SOURCE="$CONFIG_PATH"
fi
if [[ -z "$TARGET_ARG" && "$TARGET" == "auto" ]]; then
  # Codecov uses 80% for the default patch status when no explicit target is set.
  if [[ -n "$CONFIG_PATH" ]]; then
    TARGET_SOURCE="$CONFIG_PATH (auto -> Codecov default 80%)"
  else
    TARGET_SOURCE="Codecov default 80% (auto)"
  fi
  TARGET=80
fi
validate_percent "--target" "$TARGET"
validate_percent "--threshold" "$THRESHOLD"

if (( ${#SOURCE_FILES[@]} == 0 )); then
  printf 'Coverage patch report\n'
  printf '  Base:      %s (merge-base %s)\n' "$BASE" "$MB_SHORT"
  printf '  Threshold: line/branch target %.2f%%, threshold %.2f%% (target: %s; threshold: %s)\n' \
    "$TARGET" "$THRESHOLD" "$TARGET_SOURCE" "$THRESHOLD_SOURCE"
  printf '\nNo changed C# source files under src/; patch coverage is not applicable.\n'
  exit 0
fi

if [[ "$NO_RUN" != true ]]; then
  if [[ "$NO_BUILD" != true ]]; then
    echo "==> Building $CONFIGURATION"
    "$SCRIPT_DIR/prepare-solution.sh" ci
    "$SCRIPT_DIR/build-solution.sh"
  else
    [[ -f "$CI_SOLUTION" ]] || "$SCRIPT_DIR/prepare-solution.sh" ci
  fi
  echo "==> Running unit tests with coverage (net10.0 and net11.0)"
  rm -rf "$COVERAGE_DIR"
  "$SCRIPT_DIR/test.sh" unit --coverage
fi

REPORTS=()
while IFS= read -r report; do
  [[ -n "$report" ]] || continue
  REPORTS+=("$report")
done < <(find "$COVERAGE_DIR" -type f -name '*.cobertura.xml' ! -path '*/merged/*' 2>/dev/null | sort)

if (( ${#REPORTS[@]} == 0 )); then
  while IFS= read -r report; do
    [[ -n "$report" ]] || continue
    REPORTS+=("$report")
  done < <(find "$COVERAGE_DIR" -type f \( -name '*.cobertura.xml' -o -name 'Cobertura.xml' \) 2>/dev/null | sort)
fi

if (( ${#REPORTS[@]} == 0 )); then
  die "No Cobertura coverage reports found under '$COVERAGE_DIR'. Run without --no-run or pass --coverage-dir."
fi

ROOT_NORM="$(git rev-parse --show-toplevel | sed 's#\\#/#g')"
ROOT_NORM="${ROOT_NORM%/}"
FILES_TSV="$TMP_DIR/files.tsv"
DETAILS_TSV="$TMP_DIR/details.tsv"
SEEN_FILE="$TMP_DIR/seen-files.txt"
: > "$FILES_TSV"
: > "$DETAILS_TSV"
: > "$SEEN_FILE"

awk -v root="$ROOT_NORM" -v detail="$DETAILS_TSV" -v seenfile="$SEEN_FILE" '
  function attr(s, name,    key, i, rest, j) {
    key = name "=\""
    i = index(s, key)
    if (!i) return ""
    rest = substr(s, i + length(key))
    j = index(rest, "\"")
    if (!j) return ""
    return substr(rest, 1, j - 1)
  }
  function norm(p) {
    gsub(/\\/, "/", p)
    return p
  }
  function map_path(f,    rel, p, lf, lp, suffix) {
    if (index(f, root "/") == 1) {
      rel = substr(f, length(root) + 2)
    } else if (tolower(substr(f, 1, length(root) + 1)) == tolower(root "/")) {
      rel = substr(f, length(root) + 2)
    }
    if (rel != "" && (rel in changed_paths)) return rel
    lf = tolower(f)
    for (p in changed_paths) {
      if (f == p) return p
      lp = length(p)
      suffix = "/" tolower(p)
      if (length(lf) > lp && substr(lf, length(lf) - lp) == suffix) return p
    }
    return ""
  }
  NR == FNR {
    changed_paths[$1] = 1
    changed[$1 SUBSEP $2] = 1
    next
  }
  /<class / {
    fname = norm(attr($0, "filename"))
    if (fname == "") {
      current_file = ""
    } else {
      current_file = map_path(fname)
      if (current_file != "") seen_changed[current_file] = 1
    }
    next
  }
  current_file != "" && /<line / {
    number = attr($0, "number")
    if (number == "") next
    key = current_file SUBSEP number
    if (!(key in changed)) next
    line_total[key] = 1
    hits = attr($0, "hits") + 0
    if (hits > 0) line_covered[key] = 1
    cond = attr($0, "condition-coverage")
    if (cond != "") {
      p1 = index(cond, "(")
      p2 = index(cond, ")")
      if (p1 > 0 && p2 > p1) {
        inner = substr(cond, p1 + 1, p2 - p1 - 1)
        slash = index(inner, "/")
        if (slash > 0) {
          covered = substr(inner, 1, slash - 1) + 0
          total = substr(inner, slash + 1) + 0
          if (total > branch_total[key]) branch_total[key] = total
          if (covered > branch_covered[key]) branch_covered[key] = covered
        }
      }
    }
  }
  END {
    for (key in line_total) {
      split(key, parts, SUBSEP)
      f = parts[1]
      n = parts[2] + 0
      file_line_total[f]++
      line_hit = (key in line_covered) ? 1 : 0
      if (line_hit) file_line_covered[f]++
      bt = branch_total[key] + 0
      bc = branch_covered[key] + 0
      if (bc > bt) bc = bt
      if (bt > 0) {
        file_branch_total[f] += bt
        file_branch_covered[f] += bc
      }
      if (!line_hit || (bt > 0 && bc < bt)) {
        line_text = f "\t" n "\t" line_hit "\t" bc "\t" bt
        print line_text > detail
      }
    }
    for (f in file_line_total) {
      row = f "\t" file_line_total[f] "\t" file_line_covered[f] + 0 "\t" file_branch_total[f] + 0 "\t" file_branch_covered[f] + 0
      print row
    }
    for (p in seen_changed) print p > seenfile
  }
' "$CHANGED_LINES" "${REPORTS[@]}" > "$FILES_TSV"

sort -t "$(printf '\t')" -k1,1 "$FILES_TSV" -o "$FILES_TSV"
if [[ -s "$DETAILS_TSV" ]]; then
  sort -t "$(printf '\t')" -k1,1 -k2,2n "$DETAILS_TSV" -o "$DETAILS_TSV"
fi
if [[ -s "$SEEN_FILE" ]]; then
  sort -u "$SEEN_FILE" -o "$SEEN_FILE"
fi

MISSING_FILES="$(printf '%s\n' "${SOURCE_FILES[@]}" | LC_ALL=C sort | comm -23 - "$SEEN_FILE" 2>/dev/null | tr '\n' ' ' || true)"
if [[ -n "${MISSING_FILES// }" ]]; then
  printf 'warning: changed source file(s) not present in coverage reports: %s\n' "$MISSING_FILES" >&2
fi

awk -F "$(printf '\t')" \
  -v target="$TARGET" \
  -v threshold="$THRESHOLD" \
  -v target_source="$TARGET_SOURCE" \
  -v threshold_source="$THRESHOLD_SOURCE" \
  -v base="$BASE" \
  -v merge_base="$MB_SHORT" \
  -v report_count="${#REPORTS[@]}" \
  -v coverage_dir="$COVERAGE_DIR" \
  -v detail="$DETAILS_TSV" '
  BEGIN {
    required = target - threshold
    if (required < 0) required = 0
  }
  {
    f = $1
    flt = $2 + 0
    flc = $3 + 0
    fbt = $4 + 0
    fbc = $5 + 0

    total_lt += flt
    total_lc += flc
    total_bt += fbt
    total_bc += fbc
    files[++nf] = f
    file_line[f] = sprintf("%d/%d (%.2f%%)", flc, flt, (flt > 0 ? flc * 100 / flt : 0))
    file_branch[f] = (fbt > 0 ? sprintf("%d/%d (%.2f%%)", fbc, fbt, fbc * 100 / fbt) : "N/A")
    below = (flt > 0 && flc * 100 / flt + 1e-9 < required) || (fbt > 0 && fbc * 100 / fbt + 1e-9 < required)
    file_below[f] = below ? " [below required]" : ""
    if (flt > 0 && flc * 100 / flt + 1e-9 < required) line_fail = 1
    if (fbt > 0 && fbc * 100 / fbt + 1e-9 < required) branch_fail = 1
  }
  END {
    printf "Coverage patch report\n"
    printf "  Base:      %s (merge-base %s)\n", base, merge_base
    printf "  Target:    %.2f%% line/branch, threshold %.2f%% (required %.2f%%)\n", target, threshold, required
    printf "  Source:    target: %s; threshold: %s\n", target_source, threshold_source
    printf "  Reports:   %d Cobertura report(s) under %s\n", report_count, coverage_dir

    if (nf == 0) {
      while ((getline _ < detail) > 0) { }
      close(detail)
      printf "\nNo coverable changed lines found in the coverage reports.\n"
      exit 0
    }

    printf "\nChanged files:\n"
    for (i = 1; i <= nf; i++) {
      f = files[i]
      printf "  %s\n    lines: %s, branches: %s%s\n", f, file_line[f], file_branch[f], file_below[f]
    }

    detail_count = 0
    while ((getline dline < detail) > 0) {
      details[++detail_count] = dline
    }
    close(detail)
    if (detail_count > 0) {
      printf "\nUncovered or partially covered changed lines:\n"
      for (i = 1; i <= detail_count && i <= 50; i++) {
        split(details[i], p, "\t")
        if (p[3] + 0 == 0) {
          printf "  %s:%d (line uncovered)\n", p[1], p[2]
        } else {
          printf "  %s:%d (line covered, branches %d/%d)\n", p[1], p[2], p[4] + 0, p[5] + 0
        }
      }
      if (detail_count > 50) {
        printf "  ... and %d more\n", detail_count - 50
      }
    }

    line_pct = (total_lt > 0 ? total_lc * 100 / total_lt : 0)
    branch_pct = (total_bt > 0 ? total_bc * 100 / total_bt : 0)
    printf "\nSummary:\n"
    printf "  Changed lines:    %d/%d covered (%.2f%%)\n", total_lc, total_lt, line_pct
    if (total_bt > 0) {
      printf "  Changed branches: %d/%d covered (%.2f%%)\n", total_bc, total_bt, branch_pct
    } else {
      printf "  Changed branches: none on changed lines (N/A)\n"
    }

    if (total_lt == 0) {
      printf "\nPASS: no coverable changed lines found.\n"
      exit 0
    }
    if (line_fail) {
      printf "\nFAIL: changed-line coverage %.2f%% is below required %.2f%% (target %.2f%%, threshold %.2f%%).\n", line_pct, required, target, threshold
      printf "Add or update tests covering the changed lines, then rerun ./eng/scripts/coverage-diff.sh.\n"
    }
    if (branch_fail) {
      printf "\nFAIL: changed-branch coverage %.2f%% is below required %.2f%% (target %.2f%%, threshold %.2f%%).\n", branch_pct, required, target, threshold
      printf "Add or update tests covering the changed branches, then rerun ./eng/scripts/coverage-diff.sh.\n"
    }
    if (!line_fail && !branch_fail) {
      printf "\nPASS: patch coverage meets the required %.2f%% threshold.\n", required
    }
    exit (line_fail || branch_fail) ? 1 : 0
  }
' "$FILES_TSV"
