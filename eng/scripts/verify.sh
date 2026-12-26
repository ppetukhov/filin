#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/verify.sh

Runs the shared pre-PR check:
  1. prepare ci.slnx
  2. restore packages
  3. verify formatting (both passes)
  4. build in Release
  5. run unit tests

Integration tests and documentation checks are separate:
  ./eng/scripts/test.sh integration
  ./eng/scripts/check-docs.sh
EOF
}

if (($#)); then
  case "$1" in
    -h|--help)
      usage
      exit 0
      ;;
    *)
      die "Unknown argument '$1' (try --help)."
      ;;
  esac
fi

echo "==> Preparing $CI_SOLUTION"
"$SCRIPT_DIR/prepare-solution.sh" ci

echo "==> Restoring packages"
"$SCRIPT_DIR/restore.sh"

echo "==> Verifying formatting (two passes)"
"$SCRIPT_DIR/format.sh" --verify

echo "==> Building ($CONFIGURATION)"
"$SCRIPT_DIR/build-solution.sh"

echo "==> Running unit tests"
"$SCRIPT_DIR/test.sh" unit
