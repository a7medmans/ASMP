# بيانات المبيعات والمشتريات التجريبية تُزرع تلقائياً عند تشغيل الـ API (DevDemoTransactionalSeeder).
# هذا السكربت يعيد تشغيل البذر فقط عند حذف العلامة من قاعدة البيانات، أو لإضافة عينات POS إضافية.
#
# الاستخدام:
#   1) شغّل الـ API مرة واحدة — ستُنشأ فواتير على ~84 يوماً
#   2) أو: .\scripts\seed-demo-period.ps1 -ExtraPos
#
# لإعادة البذر الكامل (Sqlite dev): أعد تشغيل الـ API — قاعدة التطوير تُعاد من الصفر.

param(
    [switch]$ExtraPos
)

$ErrorActionPreference = "Stop"

Write-Host "بيانات الفترة الزمنية (DEV_SEED_PERIOD_V1) تُزرع تلقائياً مع تشغيل الـ API." -ForegroundColor Cyan
Write-Host "بعد تشغيل backend، افتح: المبيعات / المشتريات / المحاسبة" -ForegroundColor Cyan

if ($ExtraPos) {
    $scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
    & "$scriptDir\seed-demo-sales.ps1"
}
