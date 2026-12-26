#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage:
  ./eng/scripts/test.sh unit [--coverage] [dotnet test args...]
  ./eng/scripts/test.sh integration [dotnet test args...]
  ./eng/scripts/test.sh project <project.csproj> [dotnet test args...]

Runs tests against ci.slnx in Release configuration.
  unit         Unit tests (excludes Category=Integration, uses --no-build)
  integration  Integration tests (Category=Integration; requires Docker and .env)
  project      Targeted test project, for example:
               ./eng/scripts/test.sh project src/Filin/tests/Filin.Tests.csproj --filter-method "Filin.Tests.MediatorTests.SendAsync_ValidCommand_ShouldExecuteSuccessfully"

Extra arguments are passed through to dotnet test.
EOF
}

mode="${1:-}"
if [[ -z "$mode" ]]; then
  usage >&2
  exit 1
fi
if [[ "$mode" == "-h" || "$mode" == "--help" ]]; then
  usage
  exit 0
fi
shift

case "$mode" in
  unit)
    coverage=false
    extra=()
    while (($#)); do
      case "$1" in
        --coverage)
          coverage=true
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

    require_solution "$CI_SOLUTION"

    args=(
      test --solution "$CI_SOLUTION" -c "$CONFIGURATION" --no-build
      --filter-not-trait "Category=Integration"
      --ignore-exit-code 8
    )
    if [[ "$coverage" == "true" ]]; then
      args+=(
        --coverage
        --coverage-output-format cobertura
        --coverage-output coverage.cobertura.xml
        --coverage-settings eng/testing/coverage.runsettings
        --results-directory artifacts/coverage
        --results-directory-layout per-module
      )
    fi
    args+=(${extra[@]+"${extra[@]}"})

    run dotnet "${args[@]}"
    ;;
  integration)
    require_solution "$CI_SOLUTION"
    run dotnet test --solution "$CI_SOLUTION" -c "$CONFIGURATION" \
      --filter-trait "Category=Integration" \
      --ignore-exit-code 8 ${extra[@]+"${extra[@]}"}
    ;;
  project)
    project="${1:-}"
    [[ -n "$project" ]] || die "project mode requires a .csproj path."
    shift
    [[ -f "$project" ]] || die "Project '$project' not found."
    run dotnet test --project "$project" -c "$CONFIGURATION" "$@"
    ;;
  *)
    die "Unknown test mode '$mode'. Expected 'unit', 'integration', or 'project'."
    ;;
esac
