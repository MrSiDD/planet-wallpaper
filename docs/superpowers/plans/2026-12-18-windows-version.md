# Windows Version Implementation Plan

**Goal:** A Windows 11 program that behaves like the Mac app.
**Spec:** docs/superpowers/specs/2026-12-18-windows-version-design.md

## Global Constraints
- C# 5 only (the compiler built into Windows), .NET Framework 4.8 assemblies only.
- Do not change the Mac app or the asset name `Planet-Wallpaper.zip`.

## Review Focus
- Damaged or missing state.json: start a fresh rotation.
- Replacing the program while it is running (update, reinstall): rename aside, then swap.
- Offline or NASA/GitHub failing: log it, keep rotating.
- Release without the Windows zip yet: not an error.
- Uninstall when the previous wallpaper file is gone: leave the desktop as is.

## Tasks
- [ ] `windows/PlanetWallpaper.cs`: rotation, drawing, fetch, install, update, dialogs. Check: compiles; `--selftest`; `--install` with PLANET_DIR and PLANET_NO_AGENT draws 12 pictures.
- [ ] `windows/build.ps1`, `windows/test.ps1`: build the zip; install, rotate, task, wallpaper, uninstall on Windows.
- [ ] `.github/workflows/windows.yml`, release job, README. Check: CI green on branch `windows`.
