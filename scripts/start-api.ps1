# تشغيل ASMP API (Development / SQLite)
# إذا ظهر خطأ 0x800711C7 فعّل إيقاف Smart App Control من الإعدادات (انظر README في نفس المجلد).

$ErrorActionPreference = "Stop"
$ApiProject = Join-Path $PSScriptRoot "..\backend\src\ASMP.Api\ASMP.Api.csproj"
$BinDir = Join-Path $PSScriptRoot "..\backend\src\ASMP.Api\bin\Debug\net10.0"

function Test-SmartAppControlOn {
    try {
        $s = Get-MpComputerStatus -ErrorAction Stop
        return $s.SmartAppControlState -eq "On"
    } catch {
        return $false
    }
}

function Unblock-BuildOutput {
    foreach ($dir in @($BinDir, (Join-Path $PSScriptRoot "..\backend\src\ASMP.Application\bin\Debug\net10.0"),
        (Join-Path $PSScriptRoot "..\backend\src\ASMP.Infrastructure\bin\Debug\net10.0"))) {
        if (Test-Path $dir) {
            Get-ChildItem -Path $dir -Filter "*.dll" -ErrorAction SilentlyContinue | Unblock-File
        }
    }
}

Write-Host "== ASMP API ==" -ForegroundColor Cyan

if (Test-SmartAppControlOn) {
    Write-Host ""
    Write-Host "تحذير: Smart App Control مفعّل (On)." -ForegroundColor Yellow
    Write-Host "قد يمنع تشغيل ASMP.Api.dll بعد كل build (خطأ 0x800711C7)." -ForegroundColor Yellow
    Write-Host "الحل: Settings > Privacy & security > Windows Security > App & browser control > Smart App Control > Off"
    Write-Host "أو شغّل: scripts\open-sac-settings.ps1"
    Write-Host ""
}

Write-Host "Building..." -ForegroundColor Gray
dotnet build $ApiProject -c Debug | Out-Null
Unblock-BuildOutput

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5050"

Write-Host "Starting http://localhost:5050 ..." -ForegroundColor Green
Set-Location (Split-Path $ApiProject -Parent)
dotnet run --project $ApiProject --launch-profile ASMP.Api
