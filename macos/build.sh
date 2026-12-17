#!/bin/bash
# Builds "AI Status.app" for Apple silicon and Intel and packs it into dist/AIStatus.dmg. Needs Xcode.
set -euo pipefail
cd "$(dirname "$0")"
root="$(cd .. && pwd)"
# The version is kept in one place, next to the Windows program.
version="$(sed -n 's/.*const string Version = "\([0-9.]*\)".*/\1/p' "$root/src/shared/Product.cs")"
[ -n "$version" ] || { echo "version not found" >&2; exit 1; }

swift build -c release --arch arm64 --arch x86_64
bin="$(swift build -c release --arch arm64 --arch x86_64 --show-bin-path)"

stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT
app="$stage/AI Status.app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp "$bin/AIStatus" "$app/Contents/MacOS/AIStatus"
cp AppIcon.icns "$app/Contents/Resources/"
cp "$root/LICENSE.txt" "$app/Contents/Resources/"
sed "s/@VERSION@/$version/g" Info.plist > "$app/Contents/Info.plist"
plutil -lint "$app/Contents/Info.plist"
# Ad-hoc signature: required on Apple silicon, but not a replacement for an Apple developer certificate.
codesign --force --sign - "$app"
codesign --verify --strict "$app"

ln -s /Applications "$stage/Applications"
cp "$root/LICENSE.txt" "$stage/LICENSE.txt"
mkdir -p "$root/dist"
rm -rf "$root/dist/AIStatus.dmg"
hdiutil create -quiet -volname "AI Status" -srcfolder "$stage" -fs HFS+ -format UDZO "$root/dist/AIStatus.dmg"
echo "Built: $root/dist/AIStatus.dmg ($version)"
