#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd -- "$SCRIPT_DIR/../.." && pwd)"
cd "$ROOT_DIR"

CI_SOLUTION="${CI_SOLUTION:-ci.slnx}"
RELEASE_SOLUTION="${RELEASE_SOLUTION:-release.slnx}"
CONFIGURATION="${CONFIGURATION:-Release}"
FORMAT_EXCLUDED_PATHS=(
  src/Filin/tests/
  src/Filin.Abstractions/tests/
  playground/
  samples/
  benchmarks/
)

die() {
  echo "error: $*" >&2
  exit 1
}

run() {
  printf '+'
  printf ' %q' "$@"
  printf '\n'
  "$@"
}

require_solution() {
  local solution="$1"
  [[ -f "$solution" ]] || die "Solution '$solution' not found. Run ./eng/scripts/prepare-solution.sh ci first."
}
