# نشر ASMP على MonsterASP

## البنية

```
المستخدم → موقع الواجهة (Next.js + Node)
              ↓
         موقع API (.NET 10)
              ↓
         قاعدة MSSQL
```

تحتاج **موقعين** في لوحة MonsterASP:
| الموقع | الغرض | مثال |
|--------|--------|------|
| موقع API | `ASMP.Api` | `https://api-site1234.siteasp.net` |
| موقع الويب | `frontend/web` | `https://site5678.siteasp.net` |

---

## 1) إعداد MonsterASP

1. أنشئ **موقع API** من Control Panel.
2. أنشئ **موقع الويب** (للـ Next.js — يجب أن يدعم Node.js).
3. أنشئ **قاعدة MSSQL** وانسخ Connection String.
4. فعّل **WebDeploy** أو **FTP** لكل موقع.
5. فعّل **HTTPS** (Let's Encrypt) لكل موقع.

---

## 2) إعداد ملفات المشروع

### إعدادات API

```powershell
copy deploy\monsterasp\appsettings.Production.example.json deploy\monsterasp\appsettings.Production.json
```

عدّل `deploy\monsterasp\appsettings.Production.json`:

| الحقل | ماذا تضع |
|-------|----------|
| `ConnectionStrings.DefaultConnection` | Connection String من لوحة MSSQL |
| `Cors.Origins` | رابط موقع الواجهة (مع `https://`) |
| `Jwt.SigningKey` | مفتاح سري عشوائي 32+ حرف |

> هذا الملف **لا يُرفع إلى Git** (موجود في `.gitignore`).

---

## 3) بناء حزم النشر

من جذر المشروع:

```powershell
.\scripts\publish-monsterasp.ps1 `
  -ApiPublicUrl "https://api-site1234.siteasp.net" `
  -WebPublicUrl "https://site5678.siteasp.net"
```

الناتج:

```
publish\monsterasp\api\   ← ارفع إلى موقع API
publish\monsterasp\web\   ← ارفع إلى موقع الويب
```

---

## 4) الرفع إلى السيرفر

### الطريقة أ — WebDeploy (موصى بها)

1. انسخ `deploy\monsterasp\webdeploy-api.bat.example` → `webdeploy-api.bat`
2. انسخ `deploy\monsterasp\webdeploy-web.bat.example` → `webdeploy-web.bat`
3. عدّل `SOURCE_PATH` و `siteXXXX` وكلمة مرور WebDeploy من لوحة التحكم.
4. شغّل `webdeploy-api.bat` ثم `webdeploy-web.bat`.

### الطريقة ب — FTP/SFTP

1. ارفع **كل محتويات** `publish\monsterasp\api` إلى مجلد موقع API (`wwwroot`).
2. ارفع **كل محتويات** `publish\monsterasp\web` إلى مجلد موقع الويب.

### الطريقة ج — Visual Studio

1. Right-click على `ASMP.Api` → Publish.
2. Import profile من لوحة MonsterASP (`.publishSettings`).
3. للواجهة: ارفع مجلد `publish\monsterasp\web` يدوياً عبر FTP/WebDeploy.

---

## 5) التحقق

| الاختبار | الرابط المتوقع |
|----------|----------------|
| صحة API | `https://api-.../health` → `healthy` |
| جذر API | `https://api-.../` → JSON فيه `status: running` |
| الواجهة | `https://site-.../` → صفحة تسجيل الدخول |
| تسجيل دخول | `admin` / `Admin@123` |

---

## 6) استكشاف الأخطاء

| المشكلة | الحل |
|---------|------|
| CORS error في المتصفح | أضف رابط الواجهة في `Cors.Origins` وأعد نشر API |
| 502 على الواجهة | راجع `logs\node.log` — قد تحتاج تغيير `processPath` في `web.config` إلى مسار Node الكامل من MonsterASP |
| API لا يتصل بقاعدة البيانات | راجع Connection String و `Database.Provider = SqlServer` |
| 401 بعد الدخول | تأكد أن `Jwt.SigningKey` ثابت ولم يتغيّر بعد أول نشر |
| 500 على API | راجع `logs\stdout_*.log` في مجلد API |

### مسار Node على MonsterASP

إذا فشل تشغيل الواجهة بـ `processPath="node"`، جرّب في `deploy\monsterasp\web\web.config`:

```xml
processPath="C:\Program Files\nodejs\node.exe"
```

أو اسأل دعم MonsterASP عن مسار Node الصحيح لموقعك.

---

## الملفات المهمة

| الملف | الغرض |
|-------|--------|
| `scripts\publish-monsterasp.ps1` | بناء API + الواجهة |
| `deploy\monsterasp\appsettings.Production.example.json` | قالب إعدادات API |
| `backend\src\ASMP.Api\web.config` | تشغيل API على IIS |
| `deploy\monsterasp\web\web.config` | تشغيل Next.js عبر HttpPlatformHandler |
| `deploy\monsterasp\webdeploy-*.bat.example` | رفع تلقائي عبر WebDeploy |

---

## ملاحظات أمنية

- غيّر كلمة مرور `admin` فور أول دخول ناجح.
- لا ترفع `appsettings.Production.json` الحقيقي إلى Git.
- Swagger معطّل في الإنتاج (Development فقط).
