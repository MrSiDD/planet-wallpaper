#!/bin/bash
# For maintainers: builds dist/Planet-Wallpaper.zip (Apple silicon and Intel). VERSION=1.1 sets the version.
set -euo pipefail
cd "$(dirname "$0")"
VERSION="${VERSION:-1.3}"
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT
APP="$TMP/Planet Wallpaper.app"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources" "$TMP/icon.iconset" dist
sed "s/^let appVersion = \"dev\"/let appVersion = \"$VERSION\"/" switcher.swift > "$TMP/switcher.swift"
grep -q "^let appVersion = \"$VERSION\"" "$TMP/switcher.swift"
for arch in arm64 x86_64; do
  xcrun swiftc -O -target "$arch-apple-macos13" -o "$TMP/$arch" "$TMP/switcher.swift"
done
lipo -create "$TMP/arm64" "$TMP/x86_64" -output "$APP/Contents/MacOS/PlanetWallpaper"
# icon: the Saturn preview, centred on a black square
sips -c 650 650 --cropOffset 91 469 docs/preview.jpg --out "$TMP/square.png" -s format png >/dev/null
for s in 16 32 128 256 512; do
  sips -z $s $s "$TMP/square.png" --out "$TMP/icon.iconset/icon_${s}x${s}.png" >/dev/null
  sips -z $((s*2)) $((s*2)) "$TMP/square.png" --out "$TMP/icon.iconset/icon_${s}x${s}@2x.png" >/dev/null
done
iconutil -c icns "$TMP/icon.iconset" -o "$APP/Contents/Resources/AppIcon.icns"
cat > "$APP/Contents/Info.plist" <<PL
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>Planet Wallpaper</string>
<key>CFBundleIdentifier</key><string>local.planetwallpaper.app</string>
<key>CFBundleExecutable</key><string>PlanetWallpaper</string>
<key>CFBundleIconFile</key><string>AppIcon</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>$VERSION</string>
<key>CFBundleVersion</key><string>$VERSION</string>
<key>LSMinimumSystemVersion</key><string>13.0</string>
<key>NSHighResolutionCapable</key><true/>
</dict></plist>
PL
codesign --force --sign - "$APP"
rm -f dist/Planet-Wallpaper.zip
ditto -c -k --keepParent "$APP" dist/Planet-Wallpaper.zip
echo "Built dist/Planet-Wallpaper.zip"
