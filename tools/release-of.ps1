# The version of the release a submodule is on, like 2026.52.1. Stops when it isn't on a release: a release of
# vibeRacingDashboards or vibeRacingHub never contains work in progress.
# Usage:  .\tools\release-of.ps1 external\vibeRacingOverlays
param([Parameter(Mandatory = $true)][string]$Repository)

$ErrorActionPreference = 'Stop'
function Get-Tag { git -C $Repository tag --points-at HEAD --list 'v*' | Select-Object -Last 1 }
$tag = Get-Tag
if (-not $tag) {
    # a fresh checkout has no tags
    git -C $Repository fetch --quiet --tags origin
    $tag = Get-Tag
}
if (-not $tag) { throw "$Repository is not on a release (git -C $Repository checkout v...)" }
if (git -C $Repository status --porcelain --untracked-files=no) { throw "$Repository has changes of its own" }
$tag.TrimStart('v')
