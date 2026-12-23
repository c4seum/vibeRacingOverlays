# The number for a release today: year.week.version, like 2026.52.1. The week is the ISO week (as on the calendar here) with
# the year it belongs to; the version counts the releases of that week, from 1. Looks at the tags of the repository.
# Usage:  .\tools\next-version.ps1 [-Root <repository>] [-Day 2026-12-23]
param([string]$Root = (Join-Path $PSScriptRoot '..'), [datetime]$Day = (Get-Date))

$ErrorActionPreference = 'Stop'
# a week belongs to the year its Thursday is in
$thursday = $Day.Date.AddDays(3 - (([int]$Day.DayOfWeek + 6) % 7))
$week = "$($thursday.Year).$([Math]::Floor(($thursday.DayOfYear - 1) / 7) + 1)"
$last = 0
foreach ($tag in (git -C $Root tag --list "v$week.*")) { if ($tag -match '\.(\d+)$') { $last = [Math]::Max($last, [int]$Matches[1]) } }
"$week.$($last + 1)"
