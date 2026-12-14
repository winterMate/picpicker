#!/bin/sh
# Builds the installer of PicPicker for Windows.
#
# Usage: scripts/installer-windows.sh [<runtime-identifier>]
#   Runtime identifiers: win-x64 (default), win-arm64
#
# Uses the package in publish/<runtime-identifier> and builds it first if it is missing. To pack
# a newer state, run scripts/publish.sh before. The result is
# publish/PicPicker-<version>-<runtime-identifier>-setup.exe.
#
# Requires NSIS (makensis), which runs on Windows, macOS and Linux.
set -eu

rid="${1:-win-x64}"
case "$rid" in
  win-*) ;;
  *)
    echo "Usage: $0 [win-x64|win-arm64]" >&2
    exit 2
    ;;
esac

if ! command -v makensis >/dev/null 2>&1; then
  echo "makensis not found. Install NSIS: https://nsis.sourceforge.io" >&2
  exit 1
fi

root="$(cd "$(dirname "$0")/.." && pwd)"
package="$root/publish/$rid"
if [ ! -f "$package/PicPicker.exe" ]; then
  "$root/scripts/publish.sh" "$rid"
fi

version="$("$root/scripts/version.sh" show)"
installer="$root/publish/PicPicker-$version-$rid-setup.exe"

rm -f "$installer"
makensis -V2 -INPUTCHARSET UTF8 \
  "-DVERSION=$version" \
  "-DNUMERIC_VERSION=${version%%-*}" \
  "-DSOURCE_DIR=$package" \
  "-DOUT_FILE=$installer" \
  "-DICON_FILE=$root/src/PicPicker.App/Assets/picpicker.ico" \
  "$root/packaging/windows/installer.nsi"
echo "Created $installer"
