#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/restore.sh [--solution <path>] [dotnet restore args...]

Restores packages for ci.slnx by default.
EOF
}

solution="$CI_SOLUTION"
extra=()
while (($#)); do
  case "$1" in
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
      extra+=("$1")
      shift
      ;;
  esac
done

require_solution "$solution"
run dotnet restore "$solution" ${extra[@]+"${extra[@]}"}
