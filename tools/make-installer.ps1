# Build the lswitch-gui installer.
#
#   powershell -File tools\make-installer.ps1                  # publish + compile
#   powershell -File tools\make-installer.ps1 -SkipPublish     # reuse publish\
#   powershell -File tools\make-installer.ps1 -SkipCompile     # publish only
#
# Output: dist\lswitch-gui-<version>-setup.exe

param(
    [switch]$SkipPublish,
    [switch]$SkipCompile
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root 'lswitch-gui.csproj'
$iss = Join-Path $root 'installer\lswitch-gui.iss'
$publishDir = Join-Path $root 'publish'
$icon = Join-Path $root 'installer\app.ico'

$version = ([xml](Get-Content $csproj)).Project.PropertyGroup.Version
if (-not $version) { throw "No <Version> in $csproj" }
$version = ($version | Select-Object -First 1).Trim()
Write-Host "lswitch-gui $version"

if (-not $SkipPublish) {
    if (Test-Path $publishDir) { Remove-Item $publishDir -Recurse -Force }
    & dotnet publish $csproj -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true `
        -p:Version=$version -o $publishDir
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }
}

$exe = Join-Path $publishDir 'lswitch-gui.exe'
if (-not (Test-Path $exe)) { throw "Missing $exe - run without -SkipPublish" }

if (-not (Test-Path $icon)) {
    & (Join-Path $PSScriptRoot 'make-icon.ps1') -Out $icon
}

if ($SkipCompile) { return }

$iscc = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { $iscc = $cmd.Source }
}
if (-not $iscc) { throw 'Inno Setup 6 (ISCC.exe) not found - install it from jrsoftware.org (or winget install JRSoftware.InnoSetup), or pass its path' }

& $iscc "/DAppVersion=$version" $iss
if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }

Get-ChildItem (Join-Path $root 'dist') -Filter "lswitch-gui-$version-setup.exe" |
    ForEach-Object { "Installer: $($_.FullName) ($([math]::Round($_.Length / 1MB, 1)) MB)" }
