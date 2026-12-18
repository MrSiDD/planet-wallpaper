#!/bin/bash
# Removes Planet Wallpaper.
set -euo pipefail
APP="${PLANET_DIR:-$HOME/Library/Application Support/PlanetWallpaper}"
if [ -z "${PLANET_NO_AGENT:-}" ]; then
  launchctl bootout "gui/$(id -u)/local.planetwallpaper" 2>/dev/null || true
  rm -f "$HOME/Library/LaunchAgents/local.planetwallpaper.plist"
fi
# only delete a folder that really is an installation
if [ -x "$APP/Planet Wallpaper Switcher" ] || [ -x "$APP/switcher" ]; then rm -rf "$APP"; fi
echo "Removed. Pick a new wallpaper in System Settings > Wallpaper."
