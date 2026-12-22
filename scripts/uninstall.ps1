#Requires -Version 5.1
<#
.SYNOPSIS
    Uninstalls Oneko and its Start Menu shortcut. Preserves user settings unless -RemoveUserData is specified.
#>
[CmdletBinding()]
param(
    [switch]$RemoveUserData
)

$ErrorActionPreference = 'Stop'

$running = Get-Process -Name 'Oneko' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host 'Stopping running Oneko instance...' -ForegroundColor Yellow
    $running | Stop-Process -Force
    Start-Sleep -Milliseconds 500
}

$installDir = Join-Path $env:LOCALAPPDATA 'Programs\Oneko'
if (Test-Path $installDir) {
    Remove-Item -Path $installDir -Recurse -Force
    Write-Host "[OK] Removed application directory: $installDir" -ForegroundColor Green
} else {
    Write-Host "[INFO] Application directory not found: $installDir" -ForegroundColor Gray
}

$shortcutPath = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs\Oneko.lnk'
if (Test-Path $shortcutPath) {
    Remove-Item -Path $shortcutPath -Force
    Write-Host "[OK] Removed Start Menu shortcut: $shortcutPath" -ForegroundColor Green
}

# Remove HKCU Run entry if present
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path $runKey) {
    $prop = Get-ItemProperty -Path $runKey -Name 'Oneko' -ErrorAction SilentlyContinue
    if ($prop) {
        Remove-ItemProperty -Path $runKey -Name 'Oneko' -Force
        Write-Host '[OK] Removed Windows startup entry.' -ForegroundColor Green
    }
}

$userDataDir = Join-Path $env:LOCALAPPDATA 'Oneko'
if ($RemoveUserData) {
    if (Test-Path $userDataDir) {
        Remove-Item -Path $userDataDir -Recurse -Force
        Write-Host "[OK] Removed user data directory: $userDataDir" -ForegroundColor Green
    }
} else {
    Write-Host "[INFO] User settings and statistics preserved at: $userDataDir" -ForegroundColor Gray
    Write-Host '       Pass -RemoveUserData to delete them as well.' -ForegroundColor Gray
}
