#!/bin/sh
# Checks the code the way CI does, before it gets that far.
#
# Usage: scripts/check.sh [commit|all]
#   commit   what the pre-commit hook runs (the default):
#              - the packages are the ones recorded in the packages.lock.json files
#              - the build has no warnings: compiler, analyzers and code style (.editorconfig),
#                the forbidden APIs (src/BannedSymbols.txt) included
#              - the formatting is what "dotnet format" would produce
#              - the architecture rules hold (tests/PicPicker.Tests/Architecture)
#   all      the same, and every other test as well
#
# Works without the .NET SDK, inside a container: see scripts/dotnet.sh.
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
scope="${1:-commit}"

case "$scope" in
  commit | all) ;;
  *)
    echo "Usage: $0 [commit|all]" >&2
    exit 2
    ;;
esac

run() {
  echo "=== dotnet $* ==="
  "$root/scripts/dotnet.sh" "$@"
}

if ! run restore --locked-mode; then
  echo "If a package was changed on purpose: scripts/dotnet.sh restore updates the packages.lock.json files; commit them." >&2
  exit 1
fi
run build --no-restore
if ! run format --verify-no-changes --no-restore; then
  echo "scripts/dotnet.sh format fixes the formatting." >&2
  exit 1
fi

if [ "$scope" = all ]; then
  run test --no-build
else
  run test --no-build --filter-class "*ArchitectureTests"
fi
