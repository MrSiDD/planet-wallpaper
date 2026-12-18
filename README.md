# Planet Wallpaper

A wallpaper for macOS and Windows 11 that shows a different world every 2 hours, in random order, using real NASA photos.

![Saturn](docs/preview.jpg)

- 12 worlds: the Sun, the 8 planets, the Moon, Pluto and Titan. All appear before any repeats.
- Once a week it may swap one world's picture for another photo from NASA's image library.
- Or switch to **Deep Space**: 22 hand-picked pictures from the Hubble, Webb and Roman telescopes. Open the app and
  choose **Show Deep Space** (or **Show Solar System** to go back). They are downloaded when you install.
- A small background task checks every 5 minutes. No menu bar icon, no admin rights.

## Install on a Mac

Needs macOS 13 or later.

1. Download `Planet-Wallpaper.zip` from the [Releases page](https://github.com/MrSiDD/planet-wallpaper/releases/latest) and unzip it.
2. Drag **Planet Wallpaper** to Applications and open it.
3. The app is not notarized by Apple, so the first time macOS blocks it. Open
   **System Settings > Privacy & Security**, scroll down and click **Open Anyway**.
4. Click **Install**.

Open the app again to skip to the next picture, switch between the solar system and deep space, or uninstall.

### Or build it yourself

With Apple's command line tools installed (`xcode-select --install`), run `bash install.sh` in this folder.
`bash build-app.sh` makes the app zip for a release.

## Install on Windows 11

1. Download `Planet-Wallpaper-Windows.zip` from the [Releases page](https://github.com/MrSiDD/planet-wallpaper/releases/latest) and unzip it.
2. Open **Planet Wallpaper.exe**. It is not signed, so Windows may warn you: click **More info > Run anyway**.
   PCs with **Smart App Control** turned on block unsigned programs, with no way around it for this one.
3. Click **Install**.

Open it again to skip to the next picture, switch between the solar system and deep space, or uninstall.
No admin rights needed. It lives in
`%LOCALAPPDATA%\PlanetWallpaper` (with `log.txt`) and runs as the scheduled task "Planet Wallpaper (your name)".
It updates itself like the Mac version. To build it yourself, run `powershell -ExecutionPolicy Bypass -File windows\build.ps1`;
a build made that way calls itself version 0.0 and will move to the latest release.

## Use on a Mac

```sh
APP="$HOME/Library/Application Support/PlanetWallpaper"
"$APP/Planet Wallpaper Switcher" --next    # another picture now
"$APP/Planet Wallpaper Switcher" --deep    # deep space (--planets to go back)
"$APP/Planet Wallpaper Switcher" --fetch   # look for a new photo now
```

After changing your main screen, uninstall and install again (or run `bash install.sh`) to redraw the pictures at its size (on Windows too: uninstall and install again).
Newly fetched photos are kept; delete `images/Name@ID.jpg` to go back to the original.

## Uninstall on a Mac

```sh
bash uninstall.sh
```

## Privacy

It contacts NASA's, ESA/Hubble's, ESA/Webb's and STScI's image servers to download pictures, and GitHub once a day to look for a new version.

## Credits

Photos come from [images.nasa.gov](https://images.nasa.gov) and belong to their credited creators; see
[NASA's media guidelines](https://www.nasa.gov/nasa-brand-center/images-and-media/).
This project is not affiliated with or endorsed by NASA, ESA, CSA or STScI.

Deep space pictures come from [ESA/Hubble](https://esahubble.org/copyright/) and [ESA/Webb](https://esawebb.org/copyright/)
(CC BY 4.0) and from [STScI](https://www.stsci.edu/copyright) (Roman). They are not stored in this repository. Each
wallpaper shows its credit; the pictures are resized, some are cropped, and a label is added.

The weekly search filters pictures automatically, so an odd or color-enhanced one can slip through.

## Updates

From 1.2 on, the app updates itself: once a day the background program installs the latest release from this
repository, only if it is signed with the maintainer's release key. It does not replace the app in
Applications, which you only use to skip ahead or uninstall.

Coming from 1.0 or 1.1, open the new app once. An installation made with `install.sh` does not update itself.

Version 1.2 does not check signatures yet; it starts doing so once it has updated to the first signed release.

## Releasing (maintainer)

1. Push a tag such as `v1.3`. GitHub builds both apps and creates a **draft** release.
2. Download the two zips from the draft into an empty folder and run `bash sign-release.sh <that folder>`.
3. Add the two `.sig` files to the draft, then publish it.

The signing key is in `~/.planet-wallpaper/release-key.pem`. Keep a backup somewhere safe and never commit it: without
it, installed copies cannot be updated, and whoever has it can sign updates they will accept.
