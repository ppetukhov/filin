#!/usr/bin/env bash

set -euo pipefail

solution="Filin.slnx"

if [[ $# -gt 0 && "$1" != -* ]]; then
  solution="$1"
  shift
fi

exec dotnet run --project "eng/Release.Automation/src/Release.Automation.csproj" -c Release --no-launch-profile -- \
  --root . \
  --solution "$solution" \
  "$@"
