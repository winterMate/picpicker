#!/bin/sh
# Runs all tests, measures which lines of PicPicker.Core and PicPicker.App they execute, and
# fails if that is less than the share required.
#
# Usage: scripts/coverage.sh [<required percentage of lines>]
#   Without argument the share required is the one CI requires, set below.
#
# The report lies in TestResults/coverage.cobertura.xml afterwards (Cobertura format, which
# editors and CI services can display); test results as TestResults/*.trx.
set -eu

# Raise this when the coverage has risen for good, so that it cannot fall back unnoticed.
required="${1:-80}"

root="$(cd "$(dirname "$0")/.." && pwd)"
report="$root/TestResults/coverage.cobertura.xml"
rm -f "$report"

"$root/scripts/dotnet.sh" test \
  --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml \
  --report-xunit-trx --results-directory TestResults

# The first line-rate in the report is the one of everything together, as a fraction of 1.
rate="$(sed -n 's/.*<coverage[^>]* line-rate="\([0-9.]*\)".*/\1/p' "$report" | head -n 1)"
if [ -z "$rate" ]; then
  echo "No line coverage found in $report." >&2
  exit 1
fi

awk -v rate="$rate" -v required="$required" 'BEGIN {
  percentage = rate * 100
  printf "Line coverage: %.1f %% (required: %s %%)\n", percentage, required
  exit percentage + 0 < required + 0 ? 1 : 0
}'
