#!/bin/sh
# Reads, raises and checks the version of PicPicker, which follows Semantic Versioning 2.0.0
# (https://semver.org) and is set in <Version> in Directory.Build.props.
#
# Usage:
#   scripts/version.sh show                 prints the version
#   scripts/version.sh bump major|minor|patch
#                                           raises that part and resets the parts after it
#   scripts/version.sh set <version>        sets a version, e.g. 2.0.0-beta.1; it must be higher
#   scripts/version.sh check --staged       for the pre-commit hook: fails if the changes to be
#                                           committed alter the application without raising
#                                           the version
#   scripts/version.sh check <base-commit>  the same for the commits since <base-commit>
#
# Which part to raise is described in DEVELOPMENT.md, section "Version".
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
props="$root/Directory.Build.props"

# Changes to these paths change what is delivered to the user and therefore need a new version.
product_paths="src schema packaging Directory.Packages.props"

identifier='(0|[1-9][0-9]*|[0-9]*[A-Za-z-][0-9A-Za-z-]*)'
semver="^(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)(-$identifier(\\.$identifier)*)?\$"

# Prints the version found in the text of Directory.Build.props on standard input.
extract() {
  sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p'
}

validate() {
  if ! printf '%s\n' "$1" | grep -Eq "$semver"; then
    echo "\"$1\" is not a version of the form MAJOR.MINOR.PATCH[-PRERELEASE] (https://semver.org)." >&2
    exit 1
  fi
}

# Prints 1 if version $1 has precedence over version $2, -1 if it is the other way round, else 0.
compare() {
  awk -v a="$1" -v b="$2" '
    function numeric(s) { return s ~ /^[0-9]+$/ }
    function sign(x, y) { return x > y ? 1 : (x < y ? -1 : 0) }
    function compare(a, b,    ca, cb, pa, pb, na, nb, xa, xb, i, n, c) {
      ca = a; pa = ""; if ((i = index(a, "-")) > 0) { ca = substr(a, 1, i - 1); pa = substr(a, i + 1) }
      cb = b; pb = ""; if ((i = index(b, "-")) > 0) { cb = substr(b, 1, i - 1); pb = substr(b, i + 1) }
      split(ca, xa, "."); split(cb, xb, ".")
      for (i = 1; i <= 3; i++) if ((c = sign(xa[i] + 0, xb[i] + 0)) != 0) return c
      if (pa == "" || pb == "") return sign(pa == "", pb == "")
      na = split(pa, xa, "."); nb = split(pb, xb, ".")
      n = na < nb ? na : nb
      for (i = 1; i <= n; i++) {
        if (numeric(xa[i]) && numeric(xb[i])) c = sign(xa[i] + 0, xb[i] + 0)
        else if (numeric(xa[i]) != numeric(xb[i])) c = numeric(xa[i]) ? -1 : 1
        else c = sign(xa[i] "", xb[i] "")
        if (c != 0) return c
      }
      return sign(na, nb)
    }
    BEGIN { print compare(a, b) }'
}

write() {
  validate "$1"
  current="$(extract < "$props")"
  if [ "$(compare "$1" "$current")" != 1 ]; then
    echo "The new version $1 must be higher than the current version $current." >&2
    exit 1
  fi
  sed "s:<Version>.*</Version>:<Version>$1</Version>:" "$props" > "$props.tmp"
  mv "$props.tmp" "$props"
  echo "$current -> $1"
}

bump() {
  core="$(extract < "$props")"
  core="${core%%-*}"
  major="${core%%.*}"
  rest="${core#*.}"
  minor="${rest%%.*}"
  patch="${rest#*.}"
  case "$1" in
    major) write "$((major + 1)).0.0" ;;
    minor) write "$major.$((minor + 1)).0" ;;
    patch) write "$major.$minor.$((patch + 1))" ;;
    *) echo "Usage: $0 bump major|minor|patch" >&2; exit 2 ;;
  esac
}

check() {
  cd "$root"
  if [ "$1" = "--staged" ]; then
    if ! git rev-parse -q --verify HEAD > /dev/null; then exit 0; fi
    base=HEAD
    # shellcheck disable=SC2086
    changed="$(git diff --cached --name-only HEAD -- $product_paths)"
    new="$(git show :Directory.Build.props | extract)"
  else
    base="$1"
    # shellcheck disable=SC2086
    changed="$(git diff --name-only "$base" HEAD -- $product_paths)"
    new="$(git show HEAD:Directory.Build.props | extract)"
  fi
  old="$(git show "$base:Directory.Build.props" 2> /dev/null | extract)"

  validate "$new"
  if [ -z "$old" ]; then exit 0; fi
  order="$(compare "$new" "$old")"
  if [ "$order" = -1 ]; then
    echo "The version went down from $old to $new." >&2
    exit 1
  fi
  if [ -n "$changed" ] && [ "$order" != 1 ]; then
    {
      echo "The application changed, but its version is still $old. Changed:"
      printf '%s\n' "$changed" | sed 's/^/  /'
      echo "Raise the version with: scripts/version.sh bump major|minor|patch"
      echo "(DEVELOPMENT.md, section \"Version\", says which part to raise.)"
    } >&2
    exit 1
  fi
}

case "${1:-}" in
  show) [ $# -eq 1 ] || { echo "Usage: $0 show" >&2; exit 2; }; extract < "$props" ;;
  bump) [ $# -eq 2 ] || { echo "Usage: $0 bump major|minor|patch" >&2; exit 2; }; bump "$2" ;;
  set) [ $# -eq 2 ] || { echo "Usage: $0 set <version>" >&2; exit 2; }; write "$2" ;;
  check) [ $# -eq 2 ] || { echo "Usage: $0 check --staged|<base-commit>" >&2; exit 2; }; check "$2" ;;
  *) sed -n '2,/^set -eu/p' "$0" | sed '$d' | sed 's/^# \{0,1\}//' >&2; exit 2 ;;
esac
