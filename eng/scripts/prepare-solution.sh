#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/prepare-solution.sh [ci|release]

Create the generated solution file used by local checks, CI, and release:
  ci       Filin.slnx -> ci.slnx (without eng/docker/docker-compose.dcproj)
  release  Filin.slnx -> release.slnx (also without playground and test projects)

Defaults to ci.
EOF
}

mode="${1:-ci}"
case "$mode" in
  -h|--help)
    usage
    exit 0
    ;;
  ci|release)
    ;;
  *)
    die "Unknown mode '$mode'. Expected 'ci' or 'release'."
    ;;
esac

[[ -f Filin.slnx ]] || die "Filin.slnx not found in $ROOT_DIR."

if [[ "$mode" == "ci" ]]; then
  target="$CI_SOLUTION"
  run cp -f Filin.slnx "$target"
  run dotnet sln "$target" remove eng/docker/docker-compose.dcproj
else
  target="$RELEASE_SOLUTION"
  run cp -f Filin.slnx "$target"
  run dotnet sln "$target" remove eng/docker/docker-compose.dcproj

  mapfile -t projects_to_remove < <(
    dotnet sln "$target" list \
      | tr -d '\r' \
      | grep -Ei '^\.?[\\/]?playground[\\/]|(^|[\\/])tests?[\\/]|(\.|_)tests?\.[a-z]+proj$' || true
  )
  if ((${#projects_to_remove[@]} > 0)); then
    run dotnet sln "$target" remove "${projects_to_remove[@]}"
  fi
fi

echo "Wrote $target"
