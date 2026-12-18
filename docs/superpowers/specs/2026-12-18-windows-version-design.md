# Planet Wallpaper for Windows 11

## Intent
Two versions of the dynamic wallpaper: the existing Mac one, and a new one for Windows 11 that behaves the same.

## Goals
- Download `Planet-Wallpaper-Windows.zip`, unzip, double-click, click Install. No admin rights, nothing else to install.
- Same 12 worlds, a new one every 2 hours, none repeating until all have shown, drawn at the main screen's pixel size.
- Weekly new photo and daily self-update from the GitHub release.
- Opening it again offers Next World and Uninstall. Uninstall puts the previous wallpaper back where Windows allows.

## Non-goals
Tray icon, settings, code signing, Windows 10 support (it may work), changing the Mac app.

## Constraints
- The Mac updater asks for the asset `Planet-Wallpaper.zip`; that name and the Mac app must not change.
- Unsigned: SmartScreen warns; Smart App Control blocks with no override. Documented in the README.
- No Windows machine here. CI tests on GitHub's Windows runner; the visible wallpaper change needs a real Windows 11 PC.

## Approaches
1. **C# program built with the compiler that ships in Windows (.NET Framework 4.8). Chosen.** One small exe, nothing to install.
2. PowerShell script: readable, but awkward to double-click and often blocked.
3. One shared-language rewrite of both: risks the working Mac app.

## How
- `windows/PlanetWallpaper.cs` -> `PlanetWallpaper.exe`; `windows/build.ps1` builds and zips it.
- Installed in `%LOCALAPPDATA%\PlanetWallpaper`; a per-user scheduled task runs it every 5 minutes and at logon.
- Picture fit "Fit" with black background.
- Release workflow gains a Windows job that adds the second zip to the same release.

## Left to the builder
Task registration details, dialog layout, test structure.
