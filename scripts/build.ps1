#Requires -Version 5.1
<#
.SYNOPSIS
    Builds a Release self-contained single-file Windows x64 package of Oneko.
#>
[CmdletBinding()]
param(
    [string]$OutputDir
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
if (-not $OutputDir) {
    $OutputDir = Join-Path $repoRoot 'dist\win-x64'
}

Write-Host "Publishing Oneko (Release, win-x64, self-contained single-file) to $OutputDir..." -ForegroundColor Cyan

& $dotnet publish $projPath `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -o $OutputDir `
    --nologo

if ($LASTEXITCODE -ne 0) {
    Write-Error 'Publish failed.'
    exit $LASTEXITCODE
}

$publishedExe = Join-Path $OutputDir 'Oneko.exe'
if (-not (Test-Path $publishedExe)) {
    Write-Error "Published executable not found at $publishedExe"
    exit 1
}

$sizeMB = [Math]::Round((Get-Item $publishedExe).Length / 1MB, 2)
Write-Host "[OK] Published $publishedExe ($sizeMB MB)" -ForegroundColor Green
