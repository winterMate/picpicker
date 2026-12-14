#!/bin/sh
# Builds the packages of PicPicker for all target platforms inside a container, so that nothing
# but a container engine (Podman or Docker) is needed on this machine.
#
# Usage: scripts/build-all.sh [<runtime-identifier>...]
#   Runtime identifiers: win-x64, win-arm64, osx-arm64, osx-x64, linux-x64, linux-arm64
#   Without arguments, all of them are built.
#
# The results lie in publish/:
#   <runtime-identifier>/                             the package itself, as scripts/publish.sh builds it
#   PicPicker-<version>-win-*.zip and -setup.exe      Windows: archive and installer
#   PicPicker-<version>-osx-*.zip                     macOS: archive with PicPicker.app
#   PicPicker-<version>-linux-*.tar.gz                Linux: archive
#
# The engine is Podman if installed, else Docker; set CONTAINER_ENGINE to choose. The sources
# are only read: the build works on a copy inside the container and writes to publish/ alone.
set -eu

all_rids="win-x64 win-arm64 osx-arm64 osx-x64 linux-x64 linux-arm64"

for rid in "$@"; do
  case " $all_rids " in
    *" $rid "*) ;;
    *)
      echo "Usage: $0 [<runtime-identifier>...]" >&2
      echo "  Runtime identifiers: $all_rids" >&2
      exit 2
      ;;
  esac
done
if [ $# -eq 0 ]; then
  # shellcheck disable=SC2086
  set -- $all_rids
fi

# Inside the container: /src holds the sources (read-only), /work/publish is publish/ of the host.
if [ "${PICPICKER_IN_CONTAINER:-}" = 1 ]; then
  tar -C /src -c --exclude=.git --exclude=bin --exclude=obj --exclude=publish \
    --exclude=artifacts --exclude=TestResults . | tar -C /work -x
  cd /work
  version="$(scripts/version.sh show)"
  stage="$(mktemp -d)"

  for rid in "$@"; do
    echo "=== $rid ==="
    scripts/publish.sh "$rid"
    name="PicPicker-$version-$rid"
    rm -f "publish/$name.zip" "publish/$name.tar.gz"
    case "$rid" in
      win-*)
        scripts/installer-windows.sh "$rid"
        ln -sfn "/work/publish/$rid" "$stage/PicPicker"
        (cd "$stage" && zip -qr "/work/publish/$name.zip" PicPicker)
        ;;
      osx-*)
        # -y keeps the symbolic links inside the bundle as links.
        (cd "publish/$rid" && zip -qry "/work/publish/$name.zip" PicPicker.app)
        ;;
      linux-*)
        tar -C publish -czf "publish/$name.tar.gz" --transform "s:^$rid:PicPicker:" "$rid"
        ;;
    esac
  done

  # With Docker the container runs as root; hand the results to the user who started the build.
  if [ -n "${HOST_OWNER:-}" ]; then
    chown -R "$HOST_OWNER" /work/publish
  fi
  echo "=== Built version $version ==="
  ls -1 publish
  exit 0
fi

root="$(cd "$(dirname "$0")/.." && pwd)"

engine="${CONTAINER_ENGINE:-}"
if [ -z "$engine" ]; then
  if command -v podman >/dev/null 2>&1; then
    engine=podman
  elif command -v docker >/dev/null 2>&1; then
    engine=docker
  else
    echo "Neither podman nor docker found. Install one of them, or set CONTAINER_ENGINE." >&2
    exit 1
  fi
fi

image="picpicker-build"
"$engine" build -t "$image" -f "$root/scripts/container/Containerfile" "$root/scripts/container"

owner=""
if [ "$engine" = docker ] && [ "$(uname -s)" = Linux ]; then
  owner="$(id -u):$(id -g)"
fi

mkdir -p "$root/publish"
# The volume keeps the downloaded NuGet packages between builds.
"$engine" run --rm \
  -e PICPICKER_IN_CONTAINER=1 \
  -e HOST_OWNER="$owner" \
  -v "$root:/src:ro" \
  -v "$root/publish:/work/publish" \
  -v picpicker-nuget:/root/.nuget/packages \
  "$image" /src/scripts/build-all.sh "$@"
