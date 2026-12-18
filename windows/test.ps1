# Installs, uses and removes the built program on this PC. It changes the wallpaper: meant for CI or a test machine.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$app = "$env:LOCALAPPDATA\PlanetWallpaper"
$task = "Planet Wallpaper ($env:USERNAME)"
$desktop = 'HKCU:\Control Panel\Desktop'
if (Test-Path $app) { throw "Planet Wallpaper is already installed here; not touching it." }

function Run($program, [string[]]$arguments, $expected = 0) {
  $p = Start-Process $program -ArgumentList $arguments -PassThru -NoNewWindow -RedirectStandardOutput out.txt -RedirectStandardError err.txt
  $null = $p.Handle # without this ExitCode stays empty
  if (-not $p.WaitForExit(600000)) { $p.Kill(); throw "$arguments did not finish" }
  Get-Content out.txt, err.txt | Write-Host
  if ($p.ExitCode -ne $expected) { throw "$arguments exited with $($p.ExitCode): $(Get-Content err.txt -TotalCount 5)" }
}
function Check($ok, $what) { if (-not $ok) { throw "FAILED: $what" }; Write-Host "ok: $what" }
function TaskExists { cmd /c "schtasks /Query /TN `"$task`" >nul 2>&1"; $LASTEXITCODE -eq 0 }

try {
  $env:VERSION = '999.0' # higher than any release, so the branch build never updates itself away
  & "$PSScriptRoot\build.ps1"
  $exe = "$root\dist\windows\Planet Wallpaper.exe"
  $installed = "$app\Planet Wallpaper Switcher.exe"
  Run $exe '--selftest'

  # the dialog of a fresh program opens
  $window = Start-Process $exe -PassThru
  Start-Sleep 8
  $window.Refresh()
  Check ($window.MainWindowTitle -eq 'Planet Wallpaper') "a window opens when double-clicked"
  $window.Kill()

  Add-Type -AssemblyName System.Drawing
  $before = "$env:TEMP\before.bmp"
  (New-Object Drawing.Bitmap 64, 64).Save($before, [Drawing.Imaging.ImageFormat]::Bmp)
  $original = (Get-FileHash $before).Hash
  Set-ItemProperty $desktop WallPaper $before
  Set-ItemProperty $desktop WallpaperStyle '10'

  $env:PLANET_SIZE = '1920x1080'
  Run $exe '--install'
  Check (TaskExists) "the background task is registered"
  $pictures = @(Get-ChildItem "$app\images\*.jpg")
  Check ($pictures.Count -eq 12) "12 pictures"
  foreach ($f in $pictures) {
    $b = New-Object Drawing.Bitmap $f.FullName
    $corner = $b.GetPixel(0, 0); $edge = $b.GetPixel(1915, 540)
    Check ($b.Width -eq 1920 -and $b.Height -eq 1080 -and $corner.R -lt 8 -and $edge.R -lt 8) "$($f.Name): right size, black around it"
    $b.Dispose()
  }

  Check (@(Get-ChildItem "$app\deep\*.jpg").Count -eq 22) "22 deep space pictures"
  foreach ($f in Get-ChildItem "$app\deep\*.jpg") {
    # no black bars: each side has something other than pure black somewhere along it
    $b = New-Object Drawing.Bitmap $f.FullName
    $covered = $true
    foreach ($x in 2, ($b.Width - 3)) {
      $covered = $covered -and [bool](0..99 | Where-Object { $c = $b.GetPixel($x, [int]($_ * ($b.Height - 1) / 99)); ($c.R + $c.G + $c.B) -gt 6 } | Select-Object -First 1)
    }
    Check $covered "$($f.Name) covers the screen"
    $b.Dispose()
  }
  Run $installed '--deep'
  Check ((Get-ItemProperty $desktop).WallPaper -like "$app\deep\*") "switched to deep space"
  Run $installed '--next'
  Check ((Get-ItemProperty $desktop).WallPaper -like "$app\deep\*") "stays in deep space"
  Run $installed '--planets'
  Check ((Get-ItemProperty $desktop).WallPaper -like "$app\images\*") "switched back to the planets"
  Run $installed '--next'
  Check ((Get-ItemProperty $desktop).WallPaper -like "$app\images\*") "the wallpaper is one of ours"
  Check ((Get-ItemProperty $desktop).WallpaperStyle -eq '6') "picture fit is Fit"
  Set-Content "$app\state.json" '{broken'
  Run $installed '--run'
  Check ((Get-Content "$app\state.json" -Raw) -match '"current":"\w+"') "a damaged state file starts over"

  # replace the program while it is busy
  $busy = Start-Process $installed -ArgumentList '--fetch' -PassThru
  Start-Sleep 2
  Run $exe '--install'
  Check (Test-Path $installed) "reinstalled over a running program"
  if (-not $busy.WaitForExit(600000)) { $busy.Kill() }
  Run $installed '--fetch'
  Run $installed '--update'

  # like Windows overwriting its cached wallpaper: the old file no longer holds the old picture
  (New-Object Drawing.Bitmap 32, 32).Save($before, [Drawing.Imaging.ImageFormat]::Bmp)

  Run $installed '--uninstall' # from inside its own folder
  Start-Sleep 15
  Check (-not (TaskExists)) "the task is gone"
  Check (-not (Test-Path $app)) "the folder is gone"
  Check ((Get-FileHash (Get-ItemProperty $desktop).WallPaper).Hash -eq $original) "the previous picture is back"
  Check ((Get-ItemProperty $desktop).WallpaperStyle -eq '10') "the previous picture fit is back"
}
catch {
  Write-Host "::error::$("$_" -replace '\r?\n', ' ')"
  exit 1
}
