#!/bin/sh
# Builds a self-contained package of PicPicker for one platform.
#
# Usage: scripts/publish.sh <runtime-identifier>
#   Runtime identifiers: win-x64, win-arm64, osx-arm64, osx-x64, linux-x64, linux-arm64
#
# The result lies in publish/<runtime-identifier>. It contains the .NET runtime, so nothing
# needs to be installed on the machine it runs on. For macOS the files are wrapped in PicPicker.app.
set -eu

if [ $# -ne 1 ]; then
  echo "Usage: $0 <runtime-identifier>" >&2
  exit 2
fi

rid="$1"
root="$(cd "$(dirname "$0")/.." && pwd)"
output="$root/publish/$rid"
version="$("$root/scripts/version.sh" show)"
# macOS accepts only the three numbers, without the pre-release part of a version like 2.0.0-beta.1.
numeric_version="${version%%-*}"

rm -rf "$output"

case "$rid" in
  osx-*)
    bundle="$output/PicPicker.app"
    dotnet publish "$root/src/PicPicker.App" -c Release -r "$rid" --self-contained -o "$bundle/Contents/MacOS"
    sed "s/@VERSION@/$numeric_version/g" "$root/packaging/macos/Info.plist" > "$bundle/Contents/Info.plist"
    mkdir -p "$bundle/Contents/Resources"
    cp "$root/packaging/macos/PicPicker.icns" "$bundle/Contents/Resources/PicPicker.icns"
    echo "Created $bundle"
    ;;
  *)
    dotnet publish "$root/src/PicPicker.App" -c Release -r "$rid" --self-contained -o "$output"
    echo "Created $output"
    ;;
esac
