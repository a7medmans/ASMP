# تشغيل الـ API عند حظر Smart App Control

## المشكلة

```
An Application Control policy has blocked this file. (0x800711C7)
```

Windows **Smart App Control** يمنع تشغيل `ASMP.Api.dll` لأنه ملف تطوير غير موقّع وبدون سمعة في سحابة Microsoft.

## الحل (موصى به للتطوير)

1. افتح **Settings** (الإعدادات).
2. **Privacy & security** → **Windows Security** → **App & browser control**.
3. **Smart App Control settings**.
4. اختر **Off**.

> ملاحظة: إيقاف SAC من "On" قد يكون عملية لا يمكن التراجع عنها بسهولة من الإعدادات (حسب إصدار Windows). للتطوير اليومي هذا مقبول على جهاز التطوير.

## بعد الإيقاف

من PowerShell:

```powershell
cd D:\projects\asmp\scripts
.\start-api.ps1
```

أو:

```powershell
cd D:\projects\asmp\backend\src\ASMP.Api
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --launch-profile ASMP.Api
```

تحقق: http://localhost:5050/health

## بدائل

- تشغيل من **Visual Studio** (F5) بعد إيقاف SAC.
- **توقيع** الـ build بشهادة Code Signing (للإنتاج).
- جهاز/VM للتطوير بدون SAC.
