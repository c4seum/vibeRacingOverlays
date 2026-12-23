# Prints the CHANGELOG.md section of one version (used as the GitHub release notes by release.yml).
# Usage:  .\tools\changelog-section.ps1 -Version 2026.52.1 [-Out notes.md] [-Changelog file]
param([Parameter(Mandatory = $true)][string]$Version, [string]$Out, [string]$Changelog = (Join-Path $PSScriptRoot '..\CHANGELOG.md'))

$ErrorActionPreference = 'Stop'
$lines = [IO.File]::ReadAllLines((Resolve-Path $Changelog).Path)
$section = New-Object System.Collections.Generic.List[string]
$inside = $false
foreach ($line in $lines) {
    if ($line -match '^## \[') {
        if ($inside) { break }
        $inside = $line -match ('^## \[' + [regex]::Escape($Version) + '\]')
        continue
    }
    if ($line -match '^\[[^\]]+\]: ') { if ($inside) { break } else { continue } }   # link references at the end
    if ($inside) { $section.Add($line) }
}
$text = ($section -join "`n").Trim()
if (-not $text) { throw "No section for $Version in $Changelog" }
if ($Out) { [IO.File]::WriteAllText($Out, $text + "`n", (New-Object Text.UTF8Encoding $false)) } else { $text }
