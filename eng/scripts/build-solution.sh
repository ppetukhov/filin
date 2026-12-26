#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/build-solution.sh [--solution <path>] [--no-restore] [dotnet build args...]

Builds ci.slnx in Release configuration by default.
This script is for repository checks; ./build.sh and ./build.cmd run the release pipeline.
EOF
}

solution="$CI_SOLUTION"
no_restore=false
extra=()
while (($#)); do
  case "$1" in
    --solution)
      [[ $# -ge 2 ]] || die "--solution requires a path."
      solution="$2"
      shift 2
      ;;
    --no-restore)
      no_restore=true
      shift
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      extra+=("$1")
      shift
      ;;
  esac
done

require_solution "$solution"

no_restore_args=()
if [[ "$no_restore" == "true" ]]; then
  no_restore_args=(--no-restore)
fi

run dotnet build "$solution" -c "$CONFIGURATION" ${no_restore_args[@]+"${no_restore_args[@]}"} ${extra[@]+"${extra[@]}"}
