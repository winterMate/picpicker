#!/bin/sh
# Installs PicPicker on this Mac: the application into /Applications and the Finder quick
# action "Open in PicPicker" for folders into ~/Library/Services.
#
# Usage: scripts/install-macos.sh
#
# Uses the package in publish/<runtime-identifier> for this machine and builds it first if it
# is missing. To install a newer state, run scripts/publish.sh before.
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"

case "$(uname -m)" in
  arm64) rid="osx-arm64" ;;
  *) rid="osx-x64" ;;
esac

bundle="$root/publish/$rid/PicPicker.app"
if [ ! -d "$bundle" ]; then
  "$root/scripts/publish.sh" "$rid"
fi

application="/Applications/PicPicker.app"
rm -rf "$application"
ditto "$bundle" "$application"
echo "Installed $application"

workflow="Open in PicPicker.workflow"
services="$HOME/Library/Services"
mkdir -p "$services"
rm -rf "$services/$workflow"
ditto "$root/packaging/macos/$workflow" "$services/$workflow"
/System/Library/CoreServices/pbs -update
echo "Installed $services/$workflow"
