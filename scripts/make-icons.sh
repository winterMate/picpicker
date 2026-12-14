#!/bin/sh
# Builds the application icons from packaging/icon/picpicker.svg.
#
# Usage: scripts/make-icons.sh
#
# The results are checked in, so this only needs to run after the drawing has changed:
#   packaging/macos/PicPicker.icns           icon of the macOS bundle
#   src/PicPicker.App/Assets/picpicker.ico   icon of the Windows program, the installer and the window
#
# The drawing follows the macOS icon grid: a rounded square with a margin around it. Windows and
# Linux show icons without that margin, so it is cut off for the .ico file.
#
# Runs on macOS only: it uses qlmanage, sips and iconutil, which are part of macOS, and python3.
set -eu

root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

qlmanage -t -s 1024 -o "$work" "$root/packaging/icon/picpicker.svg" >/dev/null 2>&1
master="$work/picpicker.svg.png"
if [ ! -f "$master" ]; then
  echo "Could not render packaging/icon/picpicker.svg" >&2
  exit 1
fi

iconset="$work/PicPicker.iconset"
mkdir "$iconset"
for size in 16 32 128 256 512; do
  double=$((size * 2))
  sips -z "$size" "$size" "$master" --out "$iconset/icon_${size}x${size}.png" >/dev/null
  sips -z "$double" "$double" "$master" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns -o "$root/packaging/macos/PicPicker.icns" "$iconset"
echo "Created packaging/macos/PicPicker.icns"

# The rounded square is 824 of the 1024 pixels wide.
sips -c 824 824 "$master" --out "$work/tight.png" >/dev/null
sizes="16 24 32 48 64 128 256"
for size in $sizes; do
  sips -z "$size" "$size" "$work/tight.png" --out "$work/ico-$size.png" >/dev/null
done

# An .ico file is a list of pictures; each may be a PNG file as it is.
mkdir -p "$root/src/PicPicker.App/Assets"
python3 - "$root/src/PicPicker.App/Assets/picpicker.ico" "$work" $sizes <<'PYTHON'
import struct
import sys

target, work, sizes = sys.argv[1], sys.argv[2], [int(size) for size in sys.argv[3:]]
pictures = [open(f"{work}/ico-{size}.png", "rb").read() for size in sizes]

offset = 6 + 16 * len(sizes)
entries = b""
for size, picture in zip(sizes, pictures):
    entries += struct.pack("<BBBBHHII", size % 256, size % 256, 0, 0, 1, 32, len(picture), offset)
    offset += len(picture)

with open(target, "wb") as ico:
    ico.write(struct.pack("<HHH", 0, 1, len(sizes)) + entries + b"".join(pictures))
PYTHON
echo "Created src/PicPicker.App/Assets/picpicker.ico"
