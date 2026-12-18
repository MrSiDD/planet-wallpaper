#!/bin/bash
# Signs the two release zips, so installed copies accept them as updates.
# Use: download both zips from the draft release into a folder, run  bash sign-release.sh <folder>,
# then add the .sig files to the draft and publish it.
set -euo pipefail
KEY="${PLANET_KEY:-$HOME/.planet-wallpaper/release-key.pem}"
DIR="${1:?usage: bash sign-release.sh <folder with the two zips>}"
[ -f "$KEY" ] || { echo "No release key at $KEY"; exit 1; }

ours="$(openssl rsa -in "$KEY" -RSAPublicKey_out -outform DER 2>/dev/null | base64 | tr -d '\n')"
grep -qF "let releaseKey = \"$ours\"" "$(dirname "$0")/switcher.swift" ||
  { echo "This key does not match the one built into the apps."; exit 1; }

for zip in Planet-Wallpaper.zip Planet-Wallpaper-Windows.zip; do
  [ -f "$DIR/$zip" ] || { echo "Missing $DIR/$zip"; exit 1; }
  openssl dgst -sha256 -sign "$KEY" -out "$DIR/$zip.sig" "$DIR/$zip"
  echo "Signed: $DIR/$zip.sig"
done
