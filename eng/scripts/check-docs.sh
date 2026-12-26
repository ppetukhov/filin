#!/usr/bin/env bash
set -euo pipefail
source "$(dirname -- "${BASH_SOURCE[0]}")/common.sh"

MARKDOWNLINT_CLI2_VERSION="${MARKDOWNLINT_CLI2_VERSION:-0.25.0}"

usage() {
  cat <<'EOF'
Usage: ./eng/scripts/check-docs.sh [all|markdown|links]

Checks Markdown files and links:
  all       Run markdownlint-cli2 and lychee (default)
  markdown  Run markdownlint-cli2 only (requires Node/npx)
  links     Run lychee only (requires the lychee CLI on PATH)
EOF
}

mode="${1:-all}"
case "$mode" in
  -h|--help)
    usage
    exit 0
    ;;
  all|markdown|links)
    ;;
  *)
    die "Unknown mode '$mode'. Expected 'all', 'markdown', or 'links'."
    ;;
esac

check_markdown() {
  command -v npx >/dev/null 2>&1 || die "npx (Node.js) is required for Markdown linting."
  run npx --yes "markdownlint-cli2@$MARKDOWNLINT_CLI2_VERSION" "**/*.md" "!CHANGELOG.md" "#node_modules"
}

check_links() {
  command -v lychee >/dev/null 2>&1 || die "lychee is not installed. See https://github.com/lycheeverse/lychee."
  run lychee --config .lychee.toml .
}

if [[ "$mode" == "all" || "$mode" == "markdown" ]]; then
  check_markdown
fi
if [[ "$mode" == "all" || "$mode" == "links" ]]; then
  check_links
fi
