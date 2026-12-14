#!/bin/sh
# Runs the dotnet command line of the .NET SDK on this repository: the one installed on this
# machine if there is one, otherwise the one inside the container scripts/build-all.sh builds
# the packages in, so that nothing but a container engine (Podman or Docker) is needed.
#
# Usage: scripts/dotnet.sh <arguments of dotnet>
#   scripts/dotnet.sh build
#   scripts/dotnet.sh test --filter-class "*FinalizeTests"
#   scripts/dotnet.sh restore        after changing a package: updates the packages.lock.json files
#
# Set PICPICKER_DOTNET=container to use the container although an SDK is installed. The
# engine is Podman if installed, else Docker; set CONTAINER_ENGINE to choose.
#
# Inside the container the repository is at /src and is written to like on this machine:
# bin/, obj/ and the lock files change. An application started there has no screen to show.
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"

if [ "${PICPICKER_DOTNET:-}" != container ] && command -v dotnet >/dev/null 2>&1; then
  cd "$root"
  exec dotnet "$@"
fi

engine="${CONTAINER_ENGINE:-}"
if [ -z "$engine" ]; then
  if command -v podman >/dev/null 2>&1; then
    engine=podman
  elif command -v docker >/dev/null 2>&1; then
    engine=docker
  else
    echo "Neither the .NET SDK nor podman nor docker found. Install the SDK named in global.json or a container engine." >&2
    exit 1
  fi
fi

image="picpicker-build"
"$engine" build -q -t "$image" -f "$root/scripts/container/Containerfile" "$root/scripts/container" >/dev/null

# With Docker on Linux the container runs as root; hand what it wrote back to the user.
owner=""
if [ "$engine" = docker ] && [ "$(uname -s)" = Linux ]; then
  owner="$(id -u):$(id -g)"
fi

# The volume keeps the downloaded NuGet packages between runs. Variables that change what the
# tests do are passed on.
status=0
"$engine" run --rm \
  -e DOTNET_NOLOGO=1 \
  -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  -e PICPICKER_SCREENSHOTS \
  -v "$root:/src" \
  -v picpicker-nuget:/root/.nuget/packages \
  -w /src \
  "$image" dotnet "$@" || status=$?

if [ -n "$owner" ]; then
  "$engine" run --rm -v "$root:/src" "$image" chown -R "$owner" /src
fi
exit "$status"
