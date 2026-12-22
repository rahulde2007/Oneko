#Requires -Version 5.1
<#
.SYNOPSIS
    Installs Oneko for the current user and creates a Start Menu shortcut.
#>
[CmdletBinding()]
param(
    [switch]$SkipBuild,
    [switch]$LaunchAfterInstall
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$distDir = Join-Path $repoRoot 'dist\win-x64'
$distExe = Join-Path $distDir 'Oneko.exe'

if (-not $SkipBuild -or -not (Test-Path $distExe)) {
    & (Join-Path $PSScriptRoot 'build.ps1') -OutputDir $distDir
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

# Stop running Oneko instance before replacing files
$running = Get-Process -Name 'Oneko' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host 'Stopping running Oneko instance...' -ForegroundColor Yellow
    $running | Stop-Process -Force
    Start-Sleep -Milliseconds 500
}

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Oneko'
New-Item -ItemType Directory -Force -Path $installDir | Out-Null

Write-Host "Installing Oneko to $installDir..." -ForegroundColor Cyan
Copy-Item -Path (Join-Path $distDir '*') -Destination $installDir -Recurse -Force

$installedExe = Join-Path $installDir 'Oneko.exe'
if (-not (Test-Path $installedExe)) {
    Write-Error "Installation failed: $installedExe not found."
    exit 1
}

# Create Start Menu shortcut (per-user, no admin needed)
$startMenuDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
New-Item -ItemType Directory -Force -Path $startMenuDir | Out-Null
$shortcutPath = Join-Path $startMenuDir 'Oneko.lnk'

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $installedExe
$shortcut.WorkingDirectory = $installDir
$shortcut.Description = 'Oneko — Desktop Cat Companion'
$shortcut.Save()

Write-Host "[OK] Installed to $installDir" -ForegroundColor Green
Write-Host "[OK] Start Menu shortcut created: $shortcutPath" -ForegroundColor Green

if ($LaunchAfterInstall) {
    Start-Process -FilePath $installedExe -ArgumentList '--minimized'
    Write-Host '[OK] Oneko launched.' -ForegroundColor Green
}
