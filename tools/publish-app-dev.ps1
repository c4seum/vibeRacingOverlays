# Builds the local test version (DEV build) of one vibeRacing program into <root>\publish and keeps a "<name> DEV" Start
# menu shortcut. A DEV build has its own settings folder (%APPDATA%\<name>-dev), so it never touches an installed release.
# A running DEV app (from <root>\publish) is asked to exit (it saves first) and started again afterwards.
# Each repository calls this from its own publish-dev.ps1.
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [Parameter(Mandatory = $true)][string]$Root,       # of the repository
    [Parameter(Mandatory = $true)][string]$Project     # folder of the program
)

$ErrorActionPreference = 'Stop'
$dotnet = if (Get-Command dotnet -ErrorAction SilentlyContinue) { 'dotnet' } else { 'C:\Program Files\dotnet\dotnet.exe' }
$publish = Join-Path $Root 'publish'
$exe = Join-Path $publish "$Name.exe"

# closing the window can hide the app to the tray or ask a question: use the app's exit request, else close its window
$running = @(Get-Process $Name -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
foreach ($p in $running) {
    $asked = $false
    try { $ev = [Threading.EventWaitHandle]::OpenExisting("Local\$Name-exit-$($p.Id)"); [void]$ev.Set(); $ev.Dispose(); $asked = $true } catch { }
    if (-not $asked) { [void]$p.CloseMainWindow() }
    if (-not $p.WaitForExit(15000)) { throw "The DEV app (process $($p.Id)) didn't exit; close it and run this again" }
    Write-Host "Closed the running DEV app"
}

# built in a folder of its own: a program started from the ordinary build output doesn't stand in the way
& $dotnet publish $Project -c Release -r win-x64 --self-contained false -o $publish -v q -nologo
if ($LASTEXITCODE -ne 0) { throw "Publish failed" }

$sh = New-Object -ComObject WScript.Shell
$lnk = $sh.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Programs')) "$Name DEV.lnk"))
$lnk.TargetPath = $exe
$lnk.WorkingDirectory = $publish
$lnk.IconLocation = "$exe,0"
$lnk.Description = "$Name DEV (local test build)"
$lnk.Save()
Write-Host "DEV build published to $publish (Start menu: $Name DEV)"
if ($running.Count -gt 0) { Start-Process $exe -WorkingDirectory $publish; Write-Host "Started the DEV app again" }
