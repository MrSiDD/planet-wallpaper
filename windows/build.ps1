# Builds dist/Planet-Wallpaper-Windows.zip with the C# compiler that ships in Windows. VERSION sets the version.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$version = if ($env:VERSION) { $env:VERSION } else { '0.0' }
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "No C# compiler at $csc" }
$out = "$root\dist\windows"
New-Item -ItemType Directory -Force $out | Out-Null
$source = [IO.File]::ReadAllText("$PSScriptRoot\PlanetWallpaper.cs").Replace('AppVersion = "dev"', "AppVersion = `"$version`"")
[IO.File]::WriteAllText("$out\PlanetWallpaper.cs", $source, [Text.Encoding]::UTF8)
& $csc /nologo /target:winexe /optimize "/out:$out\Planet Wallpaper.exe" /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "$out\PlanetWallpaper.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Compress-Archive -Force "$out\Planet Wallpaper.exe" "$root\dist\Planet-Wallpaper-Windows.zip"
Write-Host "Built dist/Planet-Wallpaper-Windows.zip"
