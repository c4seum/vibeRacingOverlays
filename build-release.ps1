# Builds the installer and the portable zip in .\dist, see tools\build-app.ps1.
# Usage:  .\build-release.ps1 [-Version 2026.52.1]      (tools\next-version.ps1 gives the next number)
param([string]$Version = "1.0.0")

& (Join-Path $PSScriptRoot 'tools\build-app.ps1') -Name vibeRacingOverlays -Version $Version -Root $PSScriptRoot `
    -Project (Join-Path $PSScriptRoot 'src\vibeRacingOverlays.App') -Icon (Join-Path $PSScriptRoot 'src\vibeRacingOverlays.App\app.ico') `
    -Readme (Join-Path $PSScriptRoot 'dist-readme.txt') -Properties "OverlaysVersion=$Version"
