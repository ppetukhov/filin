#!/usr/bin/env bash

set -euo pipefail

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd -- "$script_dir/../.." && pwd)"

solution="Filin.slnx"

if [[ $# -gt 0 && "$1" != -* ]]; then
  solution="$1"
  shift
fi

cd "$repo_root"

exec dotnet run --project "eng/Release.Automation/src/Release.Automation.csproj" -c Release --no-launch-profile -- \
  --root . \
  --solution "$solution" \
  "$@"
