# Builds the local test version (DEV build) into .\publish, see tools\publish-app-dev.ps1.
$ErrorActionPreference = 'Stop'

# older setups used "vibeRacingOverlays.lnk" for this build; that name belongs to the installed release now
$legacy = Join-Path ([Environment]::GetFolderPath('Programs')) 'vibeRacingOverlays.lnk'
if ((Test-Path $legacy) -and ((New-Object -ComObject WScript.Shell).CreateShortcut($legacy).TargetPath -eq (Join-Path $PSScriptRoot 'publish\vibeRacingOverlays.exe'))) { [IO.File]::Delete($legacy) }

& (Join-Path $PSScriptRoot 'tools\publish-app-dev.ps1') -Name vibeRacingOverlays -Root $PSScriptRoot -Project (Join-Path $PSScriptRoot 'src\vibeRacingOverlays.App')
