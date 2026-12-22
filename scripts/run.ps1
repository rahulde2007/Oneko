#Requires -Version 5.1
<#
.SYNOPSIS
    Builds (if needed) and launches the Oneko Windows desktop application.
#>
[CmdletBinding()]
param(
    [switch]$ShowSettings
)

$ErrorActionPreference = 'Stop'

$dotnetCmd = Get-Command dotnet -ErrorAction SilentlyContinue
$dotnet = if ($dotnetCmd) { $dotnetCmd.Source } else { Join-Path $env:ProgramFiles 'dotnet\dotnet.exe' }

if (-not (Test-Path $dotnet)) {
    Write-Error '.NET 8 SDK not found. Run .\scripts\setup.ps1 first.'
    exit 1
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$projPath = Join-Path $repoRoot 'src\Oneko.Windows\Oneko.Windows.csproj'

Write-Host 'Building and launching Oneko...' -ForegroundColor Cyan
& $dotnet build $projPath -c Debug --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Error 'Build failed.'
    exit $LASTEXITCODE
}

$exePath = Join-Path $repoRoot 'src\Oneko.Windows\bin\Debug\net8.0-windows\Oneko.exe'
if (-not (Test-Path $exePath)) {
    Write-Error "Expected executable not found at $exePath"
    exit 1
}

if ($ShowSettings) {
    Start-Process -FilePath $exePath
} else {
    Start-Process -FilePath $exePath -ArgumentList '--minimized'
}

Write-Host '[OK] Oneko is running in your system tray!' -ForegroundColor Green
