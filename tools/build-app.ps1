# Builds the files to share of one vibeRacing program (vibeRacingOverlays, vibeRacingDashboards or vibeRacingHub):
#   <root>\dist\<name>-Setup-<version>.exe      installer (per-user, no admin rights, no .NET install needed)
#   <root>\dist\<name>-<version>-portable.zip   single exe, runs without installing
# Each repository calls this from its own build-release.ps1.
param(
    [Parameter(Mandatory = $true)][string]$Name,       # of the exe, the installer and the Start menu
    [Parameter(Mandatory = $true)][string]$Version,
    [Parameter(Mandatory = $true)][string]$Root,       # of the repository
    [Parameter(Mandatory = $true)][string]$Project,    # folder of the program
    [Parameter(Mandatory = $true)][string]$Icon,
    [Parameter(Mandatory = $true)][string]$Readme,     # goes into the zip as README.txt
    [string]$About, [string]$Keeps,                    # texts in the installer; no commas or semicolons (MSBuild)
    [string[]]$Properties = @()                        # version numbers, like OverlaysVersion=2026.52.1
)

$ErrorActionPreference = 'Stop'
$dotnet = if (Get-Command dotnet -ErrorAction SilentlyContinue) { 'dotnet' } else { 'C:\Program Files\dotnet\dotnet.exe' }
$artifacts = Join-Path $Root 'artifacts'
$dist = Join-Path $Root 'dist'
if (Test-Path $artifacts) { [IO.Directory]::Delete($artifacts, $true) }
New-Item -ItemType Directory -Force $artifacts, $dist | Out-Null
$versions = @($Properties | ForEach-Object { "-p:$_" })

Write-Host "1/3 Publishing $Name $Version (self-contained single file, win-x64)..."
& $dotnet publish $Project -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true `
    -p:DebugType=none -p:ReleaseBuild=true @versions -o (Join-Path $artifacts 'app') -v q -nologo
if ($LASTEXITCODE -ne 0) { throw "App publish failed" }
$appExe = Join-Path $artifacts "app\$Name.exe"
$built = (Get-Item $appExe).VersionInfo.FileVersion
if ($built -ne "$Version.0") { throw "$Name.exe has version $built instead of $Version" }

Write-Host "2/3 Building the uninstaller and the installer..."
$setupProj = Join-Path $PSScriptRoot '..\src\vibeRacingOverlays.Setup'
$texts = @("-p:SetupApp=$Name", "-p:SetupIcon=$Icon", "-p:Version=$Version")
if ($About) { $texts += "-p:SetupAbout=$About" }
if ($Keeps) { $texts += "-p:SetupKeeps=$Keeps" }
& $dotnet build $setupProj -c Release @texts -o (Join-Path $artifacts 'uninstaller') -v q -nologo --no-incremental
if ($LASTEXITCODE -ne 0) { throw "Uninstaller build failed" }
$uninstallerExe = Join-Path $artifacts 'uninstall.exe'
Copy-Item (Join-Path $artifacts 'uninstaller\vibeRacingOverlays-Setup.exe') $uninstallerExe
# the uninstaller must not contain the app (stale build output would make every install twice as large)
if ((Get-Item $uninstallerExe).Length -gt 1MB) { throw "Uninstaller unexpectedly contains the app payload" }
& $dotnet build $setupProj -c Release @texts -p:PayloadPath="$appExe" -p:UninstallerPath="$uninstallerExe" `
    -o (Join-Path $artifacts 'setup') -v q -nologo --no-incremental
if ($LASTEXITCODE -ne 0) { throw "Setup build failed" }

Write-Host "3/3 Packaging..."
Copy-Item (Join-Path $artifacts 'setup\vibeRacingOverlays-Setup.exe') (Join-Path $dist "$Name-Setup-$Version.exe") -Force
$portableDir = Join-Path $artifacts 'portable'
New-Item -ItemType Directory -Force $portableDir | Out-Null
Copy-Item $appExe $portableDir
Copy-Item $Readme (Join-Path $portableDir 'README.txt')
# licences of the bundled widget fonts (SIL OFL: they go with every copy; the installer's exe carries them in the font files)
Copy-Item (Join-Path $PSScriptRoot '..\src\vibeRacingOverlays.App\Fonts\FONT-LICENSES.txt') $portableDir
$zip = Join-Path $dist "$Name-$Version-portable.zip"
if (Test-Path $zip) { [IO.File]::Delete($zip) }
Compress-Archive -Path (Join-Path $portableDir '*') -DestinationPath $zip

Get-ChildItem $dist | Where-Object { $_.Name -like "*$Version*" } | ForEach-Object { "{0,-45} {1,6:N1} MB" -f $_.Name, ($_.Length / 1MB) }
