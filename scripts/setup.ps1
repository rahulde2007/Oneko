#Requires -Version 5.1
<#
.SYNOPSIS
    Checks prerequisites and prepares the Oneko Windows Desktop project.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

function Get-DotNetExe {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }

    $programFiles = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
    if (Test-Path $programFiles) { return $programFiles }

    $localDotNet = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet\dotnet.exe'
    if (Test-Path $localDotNet) { return $localDotNet }

    return $null
}

Write-Host '=== Oneko Windows Setup ===' -ForegroundColor Cyan

# 1. Check OS compatibility (Windows 10 / 11)
$osVersion = [System.Environment]::OSVersion.Version
if ($osVersion.Major -lt 10) {
    Write-Error "Oneko requires Windows 10 or Windows 11 (detected $($osVersion.ToString()))."
    exit 1
}
Write-Host "[OK] Windows $($osVersion.Major).$($osVersion.Minor) (Build $($osVersion.Build))" -ForegroundColor Green

# 2. Check .NET 8 SDK
$dotnet = Get-DotNetExe
if (-not $dotnet) {
    Write-Host '[ERROR] .NET SDK was not found.' -ForegroundColor Red
    Write-Host ''
    Write-Host 'Install .NET 8 SDK using winget:' -ForegroundColor Yellow
    Write-Host '  winget install Microsoft.DotNet.SDK.8'
    Write-Host 'Or download from:' -ForegroundColor Yellow
    Write-Host '  https://dotnet.microsoft.com/download/dotnet/8.0'
    exit 1
}

$sdks = & $dotnet --list-sdks 2>$null
$hasNet8 = $sdks | Where-Object { $_ -match '^8\.' }
if (-not $hasNet8) {
    Write-Host '[ERROR] .NET 8 SDK is required, but only these SDKs were found:' -ForegroundColor Red
    $sdks | ForEach-Object { Write-Host "  $_" }
    Write-Host 'Install .NET 8 SDK with: winget install Microsoft.DotNet.SDK.8' -ForegroundColor Yellow
    exit 1
}
Write-Host "[OK] .NET 8 SDK found: $($hasNet8 | Select-Object -First 1)" -ForegroundColor Green

# 3. Verify project files and assets
$repoRoot = Split-Path -Parent $PSScriptRoot
$projPath = Join-Path $repoRoot 'src\Oneko.Windows\Oneko.Windows.csproj'
$testProjPath = Join-Path $repoRoot 'tests\Oneko.Windows.Tests\Oneko.Windows.Tests.csproj'
$iconPath = Join-Path $repoRoot 'assets\icon.png'
$classicGif = Join-Path $repoRoot 'src\Oneko.Web\assets\oneko.gif'

foreach ($required in @($projPath, $iconPath, $classicGif)) {
    if (-not (Test-Path $required)) {
        Write-Error "Missing required project file: $required"
        exit 1
    }
}
Write-Host '[OK] Core project files and sprite assets verified.' -ForegroundColor Green

# 4. Restore dependencies
Write-Host 'Restoring NuGet dependencies...' -ForegroundColor Cyan
& $dotnet restore $projPath
if ($LASTEXITCODE -ne 0) {
    Write-Error 'Failed to restore Oneko.Windows dependencies.'
    exit $LASTEXITCODE
}

if (Test-Path $testProjPath) {
    & $dotnet restore $testProjPath
    if ($LASTEXITCODE -ne 0) {
        Write-Error 'Failed to restore Oneko.Windows.Tests dependencies.'
        exit $LASTEXITCODE
    }
}

Write-Host ''
Write-Host 'Setup complete! Next commands:' -ForegroundColor Green
Write-Host '  .\scripts\run.ps1     # Launch Oneko from source'
Write-Host '  .\scripts\build.ps1   # Build Release self-contained executable'
Write-Host '  .\scripts\install.ps1 # Install per-user with Start Menu shortcut'
