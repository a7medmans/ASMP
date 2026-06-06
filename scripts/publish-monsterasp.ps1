#Requires -Version 5.1
<#
.SYNOPSIS
  Build MonsterASP deployment packages for API and Next.js frontend.

.EXAMPLE
  .\scripts\publish-monsterasp.ps1 `
    -ApiPublicUrl "https://api-site1234.siteasp.net" `
    -WebPublicUrl "https://site5678.siteasp.net"
#>
param(
    [Parameter(Mandatory = $true)]
    [string]$ApiPublicUrl,

    [Parameter(Mandatory = $true)]
    [string]$WebPublicUrl,

    [string]$OutputRoot = "",

    [switch]$SkipNpmCi
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Resolve-Path (Join-Path $scriptDir "..")
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot "publish\monsterasp"
}
$deployDir = Join-Path $repoRoot "deploy\monsterasp"
$configPath = Join-Path $deployDir "appsettings.Production.json"
$configExample = Join-Path $deployDir "appsettings.Production.example.json"

if (-not (Test-Path $configPath)) {
    Copy-Item $configExample $configPath
    Write-Host ""
    Write-Host "Created: $configPath" -ForegroundColor Yellow
    Write-Host "Edit Connection String, CORS, and JWT, then run this script again." -ForegroundColor Yellow
    exit 1
}

$apiPublic = $ApiPublicUrl.Trim().TrimEnd("/")
$webPublic = $WebPublicUrl.Trim().TrimEnd("/")

Write-Host "==> Publishing API..." -ForegroundColor Cyan
$apiProject = Join-Path $repoRoot "backend\src\ASMP.Api\ASMP.Api.csproj"
$apiOut = Join-Path $OutputRoot "api"
if (Test-Path $apiOut) { Remove-Item $apiOut -Recurse -Force }
New-Item -ItemType Directory -Path $apiOut -Force | Out-Null

dotnet publish $apiProject -c Release -o $apiOut
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for API" }

Copy-Item $configPath (Join-Path $apiOut "appsettings.Production.json") -Force
New-Item -ItemType Directory -Path (Join-Path $apiOut "logs") -Force | Out-Null

Write-Host "==> Building frontend (Next.js)..." -ForegroundColor Cyan
$webDir = Join-Path $repoRoot "frontend\web"
Push-Location $webDir
try {
    $env:NEXT_PUBLIC_API_BASE_URL = $apiPublic
    if (-not $SkipNpmCi) {
        npm ci
        if ($LASTEXITCODE -ne 0) { throw "npm ci failed" }
    }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "npm run build failed" }
}
finally {
    Pop-Location
}

Write-Host "==> Assembling web deployment package..." -ForegroundColor Cyan
$webOut = Join-Path $OutputRoot "web"
if (Test-Path $webOut) { Remove-Item $webOut -Recurse -Force }

$standalone = Join-Path $webDir ".next\standalone"
if (-not (Test-Path $standalone)) {
    throw "Missing .next\standalone - ensure output: standalone in next.config.ts"
}

Copy-Item $standalone $webOut -Recurse
Copy-Item (Join-Path $webDir ".next\static") (Join-Path $webOut ".next\static") -Recurse
if (Test-Path (Join-Path $webDir "public")) {
    Copy-Item (Join-Path $webDir "public") (Join-Path $webOut "public") -Recurse
}

$webConfigTemplate = Join-Path $deployDir "web\web.config"
$webConfigDest = Join-Path $webOut "web.config"
Copy-Item $webConfigTemplate $webConfigDest -Force
(Get-Content $webConfigDest -Raw) -replace "__API_BASE_URL__", $apiPublic | Set-Content $webConfigDest -Encoding UTF8
New-Item -ItemType Directory -Path (Join-Path $webOut "logs") -Force | Out-Null

Write-Host ""
Write-Host "Build complete." -ForegroundColor Green
Write-Host ""
Write-Host "Upload these folders to MonsterASP:"
Write-Host "  API : $apiOut"
Write-Host "  WEB : $webOut"
Write-Host ""
Write-Host "Verify after upload:"
Write-Host "  $apiPublic/health"
Write-Host "  $webPublic"
Write-Host ""
Write-Host "Default login (first run): admin / Admin@123"
