<#
.SYNOPSIS
  Builds Emberway's normal and dev Windows builds, zips them, and (with -Publish) uploads both to a GitHub Release.

.EXAMPLE
  ./Tools/Release/release.ps1 -Version 1.1.0                 # build + zip only (Builds/*.zip)
  ./Tools/Release/release.ps1 -Version 1.1.0 -Publish        # ... and create GitHub release v1.1.0 with both zips
  ./Tools/Release/release.ps1 -Version 1.1.0 -Publish -Prerelease
  ./Tools/Release/release.ps1 -Version 1.1.0 -SkipBuild -Publish   # re-zip / publish builds you already made

.NOTES
  The Unity Editor must be CLOSED for this project (batch mode can't open a project that's already open), and
  Unity Hub must be running and signed in (licensing). Needs the GitHub CLI (`gh auth login`) for -Publish.
  See Docs/Release.md.
#>
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [switch]$Publish,
    [switch]$Prerelease,
    [switch]$SkipBuild,
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.3.15f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"
$Version = $Version.TrimStart("v")
$Root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$Builds = Join-Path $Root "Builds"
$Tag = "v$Version"

function Step($text) { Write-Host "`n== $text" -ForegroundColor Yellow }

function Invoke-UnityBuild([string]$Method, [string]$LogName) {
    $log = Join-Path $Builds $LogName
    Write-Host "Unity $Method (log: $log)"
    $p = Start-Process -FilePath $Unity -Wait -PassThru -NoNewWindow -ArgumentList @(
        "-batchmode", "-quit", "-projectPath", "`"$Root`"",
        "-executeMethod", $Method, "-emberwayVersion", $Version, "-logFile", "`"$log`"")
    if ($p.ExitCode -ne 0) {
        Get-Content $log -Tail 40 | Write-Host
        throw "$Method failed (exit $($p.ExitCode)). Full log: $log"
    }
}

function New-Zip([string]$Folder, [string]$Zip) {
    if (-not (Test-Path $Folder)) { throw "Missing build folder $Folder" }
    if (Test-Path $Zip) { Remove-Item $Zip -Force }
    # Burst debug symbols are for crash debugging only and are not meant to ship.
    $items = Get-ChildItem $Folder | Where-Object { $_.Name -notlike "*_DoNotShip" }
    Compress-Archive -Path $items.FullName -DestinationPath $Zip -CompressionLevel Optimal
    "{0}  ({1:N1} MB)" -f $Zip, ((Get-Item $Zip).Length / 1MB) | Write-Host
}

New-Item -ItemType Directory -Force $Builds | Out-Null

if (-not $SkipBuild) {
    Step "Checks"
    if (-not (Test-Path $Unity)) { throw "Unity not found at $Unity (pass -Unity <path to Unity.exe>)" }
    if (Test-Path (Join-Path $Root "Temp\UnityLockfile")) {
        try { [IO.File]::Open((Join-Path $Root "Temp\UnityLockfile"), "Open", "ReadWrite", "None").Close() }
        catch { throw "The Unity Editor has this project open. Close it and run again." }
    }

    Step "Release build $Version"
    Invoke-UnityBuild "ReleaseBuildTool.BuildFromCommandLine" "build-release.log"
    Step "Dev build $Version"
    Invoke-UnityBuild "ReleaseBuildTool.BuildDevFromCommandLine" "build-dev.log"
}

Step "Zip"
$zipRelease = Join-Path $Builds "Emberway-$Version-windows.zip"
$zipDev = Join-Path $Builds "Emberway-$Version-dev-windows.zip"
New-Zip (Join-Path $Builds "Emberway-$Version") $zipRelease
New-Zip (Join-Path $Builds "Emberway-$Version-dev") $zipDev

if (-not $Publish) {
    Write-Host "`nDone. To publish: ./Tools/Release/release.ps1 -Version $Version -SkipBuild -Publish" -ForegroundColor Green
    return
}

Step "GitHub release $Tag"
Push-Location $Root
try {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) { throw "GitHub CLI (gh) not installed." }
    git fetch origin main --quiet
    $ahead = (git rev-list --count origin/main..HEAD).Trim()
    if ($ahead -ne "0") { throw "$ahead local commit(s) aren't pushed. Push first so the release tag matches the build." }

    $notes = Join-Path $Builds "release-notes.md"
    @"
## Emberway $Version (Windows)

**Download one:**
- **Emberway-$Version-windows.zip**: the game. Unzip anywhere and run ``Emberway.exe``.
- **Emberway-$Version-dev-windows.zip**: development build for testers. Dev mode is on (pause menu: **Dev: Cutscenes**, **Dev: Teleport**), errors show on screen, and the Unity profiler can attach.

Saves are shared between the two builds (``%USERPROFILE%\AppData\LocalLow\AceAryan\Emberway``).

See [Docs/Changelog.md](https://github.com/AceAryan/Emberway/blob/$Tag/Docs/Changelog.md) for what's new.
"@ | Set-Content -Encoding utf8 $notes

    $ghArgs = @("release", "create", $Tag, $zipRelease, $zipDev, "--title", "Emberway $Version", "--notes-file", $notes, "--target", "main")
    if ($Prerelease) { $ghArgs += "--prerelease" }
    & gh @ghArgs
    if ($LASTEXITCODE -ne 0) { throw "gh release create failed." }
}
finally { Pop-Location }
Write-Host "`nPublished $Tag." -ForegroundColor Green
