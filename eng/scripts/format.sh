#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/format.sh [--verify|--fix] [--solution <path>]

Runs both dotnet format passes required by the generated code:
  --verify  Check formatting without changing files (default)
  --fix     Apply formatting changes

Uses ci.slnx by default.
EOF
}

mode="verify"
solution="$CI_SOLUTION"
while (($#)); do
  case "$1" in
    --verify)
      mode="verify"
      shift
      ;;
    --fix)
      mode="fix"
      shift
      ;;
    --solution)
      [[ $# -ge 2 ]] || die "--solution requires a path."
      solution="$2"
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

require_solution "$solution"

verify_args=()
if [[ "$mode" == "verify" ]]; then
  verify_args=(--verify-no-changes)
fi

run dotnet format "$solution" ${verify_args[@]+"${verify_args[@]}"} --no-restore \
  --exclude "${FORMAT_EXCLUDED_PATHS[@]}"

run dotnet format "$solution" ${verify_args[@]+"${verify_args[@]}"} --no-restore \
  --include "${FORMAT_EXCLUDED_PATHS[@]}" \
  --exclude-diagnostics CS0246 CS0535
