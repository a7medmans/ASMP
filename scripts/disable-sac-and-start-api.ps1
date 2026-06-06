#Requires -RunAsAdministrator
<#
  إيقاف Smart App Control وتشغيل ASMP API.
  شغّل بالنقر الأيمن > Run with PowerShell (كمسؤول)
  أو: powershell -ExecutionPolicy Bypass -File disable-sac-and-start-api.ps1
#>
$ErrorActionPreference = "Stop"

$policyPath = "HKLM:\SYSTEM\CurrentControlSet\Control\CI\Policy"
$policyName = "VerifiedAndReputablePolicyState"

Write-Host "== تعطيل Smart App Control ==" -ForegroundColor Cyan
if (-not (Test-Path $policyPath)) {
    New-Item -Path $policyPath -Force | Out-Null
}
Set-ItemProperty -Path $policyPath -Name $policyName -Value 0 -Type DWord -Force
Write-Host "Registry: $policyName = 0 (Off)" -ForegroundColor Green

$ciTool = @(
    "$env:ProgramFiles\Windows Defender\CiTool.exe",
    "$env:SystemRoot\System32\CiTool.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1

if ($ciTool) {
    Write-Host "Refreshing policy: $ciTool -r" -ForegroundColor Gray
    & $ciTool -r
} else {
    Write-Host "CiTool.exe not found — restart Windows if API still blocked." -ForegroundColor Yellow
}

Start-Sleep -Seconds 2
$sac = (Get-MpComputerStatus -ErrorAction SilentlyContinue).SmartAppControlState
Write-Host "SmartAppControlState: $sac" -ForegroundColor $(if ($sac -eq "Off") { "Green" } else { "Yellow" })

$root = Split-Path $PSScriptRoot -Parent
$apiProject = Join-Path $root "backend\src\ASMP.Api\ASMP.Api.csproj"
$binDir = Join-Path $root "backend\src\ASMP.Api\bin\Debug\net10.0"

Write-Host "`n== بناء وتشغيل API ==" -ForegroundColor Cyan
dotnet build $apiProject -c Debug | Out-Null
if (Test-Path $binDir) {
    Get-ChildItem $binDir -Filter "*.dll" | Unblock-File
}

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5050"

Set-Location (Split-Path $apiProject -Parent)
Write-Host "http://localhost:5050" -ForegroundColor Green
dotnet run --project $apiProject --launch-profile ASMP.Api --no-build
