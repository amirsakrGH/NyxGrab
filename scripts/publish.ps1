# Builds dist\NyxGrab (self-contained, single file), the portable zip, and the installer if Inno Setup is installed.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$dist = Join-Path $root 'dist'

if (-not (Test-Path (Join-Path $root 'src\NyxGrab\Tools\yt-dlp.exe'))) { & (Join-Path $PSScriptRoot 'fetch-tools.ps1') }

Remove-Item $dist -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish (Join-Path $root 'src\NyxGrab\NyxGrab.csproj') -c Release --self-contained -o (Join-Path $dist 'NyxGrab')
if ($LASTEXITCODE) { throw 'publish failed' }
Remove-Item (Join-Path $dist 'NyxGrab\*.pdb') -ErrorAction SilentlyContinue

Compress-Archive (Join-Path $dist 'NyxGrab\*') (Join-Path $dist 'NyxGrab-portable.zip')

$iscc = @("${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe", "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($iscc) { & $iscc (Join-Path $root 'installer\NyxGrab.iss') } else { Write-Warning 'Inno Setup 6 not found: skipped the installer (portable zip was built).' }
