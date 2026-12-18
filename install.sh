#!/bin/bash
# Installs Planet Wallpaper for the current user. No admin rights needed.
set -euo pipefail
SRC="$(cd "$(dirname "$0")" && pwd)"
APP="${PLANET_DIR:-$HOME/Library/Application Support/PlanetWallpaper}"
PLIST="$HOME/Library/LaunchAgents/local.planetwallpaper.plist"

[ "$(uname)" = Darwin ] || { echo "This only works on macOS."; exit 1; }
if ! xcrun --find swiftc >/dev/null 2>&1; then
  echo "Apple's command line tools are needed. Run:  xcode-select --install"
  echo "then run this installer again."
  exit 1
fi

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

echo "Downloading 12 photos from NASA..."
for p in Sun:PIA26681 Mercury:PIA15162 Venus:PIA23791 Earth:PIA18033 Moon:PIA00405 Mars:PIA00407 \
         Jupiter:PIA02873 Saturn:PIA11141 Uranus:PIA18182 Neptune:PIA01492 Pluto:PIA19952 Titan:PIA06230; do
  name="${p%:*}"; id="${p#*:}"
  echo "  $name"
  curl -fsSL --retry 3 -m 300 -o "$TMP/$name.jpg" "https://images-assets.nasa.gov/image/$id/$id~orig.jpg" ||
    { echo "Could not download $name. Check your connection and run this again."; exit 1; }
done

echo "Building..."
mkdir -p "$APP"
xcrun swiftc -O -o "$APP/Planet Wallpaper Switcher" "$SRC/switcher.swift"
"$APP/Planet Wallpaper Switcher" --build "$TMP"
rm -f "$APP/switcher" # its name in 1.0
cp "$SRC/uninstall.sh" "$APP/"

if [ -n "${PLANET_NO_AGENT:-}" ]; then echo "Built in $APP (not activated)."; exit 0; fi

# keep the settings from before the first install
STORE="$HOME/Library/Application Support/com.apple.wallpaper/Store/Index.plist"
if [ -f "$STORE" ] && [ ! -f "$APP/previous-wallpaper-backup.plist" ]; then
  cp "$STORE" "$APP/previous-wallpaper-backup.plist"
fi

mkdir -p "$(dirname "$PLIST")"
cat > "$PLIST" <<PL
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>Label</key><string>local.planetwallpaper</string>
<key>ProgramArguments</key><array><string>$APP/Planet Wallpaper Switcher</string></array>
<key>RunAtLoad</key><true/>
<key>StartInterval</key><integer>300</integer>
<key>StandardOutPath</key><string>$APP/log.txt</string>
<key>StandardErrorPath</key><string>$APP/log.txt</string>
</dict></plist>
PL
launchctl bootout "gui/$(id -u)/local.planetwallpaper" 2>/dev/null || true
sleep 1
launchctl bootstrap "gui/$(id -u)" "$PLIST"
echo "Done. Your first world appears in a few seconds."
