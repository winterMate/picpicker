#!/bin/sh
# Searches for credentials (passwords, tokens, private keys) with gitleaks, which runs from its
# public container image, so that nothing but a container engine (Podman or Docker) is needed.
#
# Usage: scripts/secrets.sh [staged|history]
#   staged    the files that are part of the next commit, as they are staged (the default):
#             what the pre-commit hook runs
#   history   every commit that a branch or tag of this clone leads to
#
# Ends with status 1 if something was found and names the file and the line; the value itself
# is not printed. A finding that is no credential is marked in its line with the comment
# "gitleaks:allow". The engine is Podman if installed, else Docker; set CONTAINER_ENGINE to
# choose.
set -eu

# gitleaks 8.30.1. The digest is the one of the image for all platforms, so that it cannot be
# exchanged under the same name. For another version it is the digest among those that
# "podman image inspect ghcr.io/gitleaks/gitleaks:v<version>" lists under RepoDigests for which
# "podman manifest inspect" names several platforms.
image="ghcr.io/gitleaks/gitleaks@sha256:c00b6bd0aeb3071cbcb79009cb16a60dd9e0a7c60e2be9ab65d25e6bc8abbb7f"

scope="${1:-staged}"
case "$scope" in
  staged | history) ;;
  *)
    echo "Usage: $0 [staged|history]" >&2
    exit 2
    ;;
esac

root="$(git rev-parse --show-toplevel)"
cd "$root"

engine="${CONTAINER_ENGINE:-}"
if [ -z "$engine" ]; then
  if command -v podman >/dev/null 2>&1; then
    engine=podman
  elif command -v docker >/dev/null 2>&1; then
    engine=docker
  else
    echo "Neither podman nor docker found, so the search for credentials cannot run." >&2
    echo "Install one of them, or set CONTAINER_ENGINE." >&2
    exit 1
  fi
fi

folder="$(mktemp -d)"
trap 'rm -rf "$folder"' EXIT

if [ "$scope" = staged ]; then
  # The staged state of the files, not the working folder: that is what gets committed. It is
  # copied out, so that the container needs neither git nor the repository.
  if git diff --cached --quiet --diff-filter=ACMR; then
    exit 0
  fi
  git diff --cached --name-only --diff-filter=ACMR -z | git checkout-index --prefix="$folder/" -z --stdin
  what="the files to be committed"
else
  # The changes of every commit with its message, as one text per commit.
  for commit in $(git rev-list --all); do
    git show --format='%H%n%an%n%s%n%b' --unified=0 "$commit" > "$folder/$commit.patch"
  done
  what="the history"
fi

if "$engine" run --rm -v "$folder:/scan:ro" "$image" dir /scan --no-banner --redact --verbose; then
  exit 0
fi

echo >&2
echo "gitleaks found what looks like credentials in $what, see above." >&2
if [ "$scope" = staged ]; then
  echo "Nothing was committed. Remove them and stage the files again; a credential that was" >&2
  echo "ever pushed must be revoked as well." >&2
else
  echo "In the history a file is named after its commit." >&2
fi
exit 1
