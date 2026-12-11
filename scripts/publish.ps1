# Builds dist\NyxGrab (self-contained, single file), the portable zip, and the installer if Inno Setup is installed.
# -Step app builds only dist\NyxGrab; -Step package only zips it and builds the installer.
# The release workflow runs them apart so it can sign NyxGrab.exe in between.
param([ValidateSet('all', 'app', 'package')][string]$Step = 'all')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dist = Join-Path $root 'dist'
$csproj = Join-Path $root 'src\NyxGrab\NyxGrab.csproj'
# the csproj is the single source of the version (app, installer, and the release tag check)
$version = (dotnet msbuild $csproj -getProperty:Version).Trim()
if ($LASTEXITCODE -or -not $version) { throw 'could not read Version from the csproj' }

if (-not (Test-Path (Join-Path $root 'src\NyxGrab\Tools\yt-dlp.exe'))) { & (Join-Path $PSScriptRoot 'fetch-tools.ps1') }

if ($Step -ne 'package') {
    Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
    dotnet publish $csproj -c Release --self-contained -o (Join-Path $dist 'NyxGrab')
    if ($LASTEXITCODE) { throw 'publish failed' }
    Remove-Item (Join-Path $dist 'NyxGrab\*.pdb') -ErrorAction SilentlyContinue
    if ($Step -eq 'app') { return }
}
Remove-Item (Join-Path $dist 'NyxGrab-*') -ErrorAction SilentlyContinue

Compress-Archive (Join-Path $dist 'NyxGrab\*') (Join-Path $dist 'NyxGrab-portable.zip')

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) { & $iscc "/DAppVersion=$version" (Join-Path $root 'installer\NyxGrab.iss'); if ($LASTEXITCODE) { throw 'installer build failed' } } else { Write-Warning 'Inno Setup 6 not found: skipped the installer (portable zip was built).' }
