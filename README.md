# ASMP — Automotive Service Management Platform

منصة إدارة مراكز خدمات السيارات (MVP)

## 🏗️ البنية

```
asmp/
├── backend/                 # ASP.NET Core 10 API
│   ├── src/
│   │   ├── ASMP.Domain/         # Entities, Value Objects
│   │   ├── ASMP.Application/    # DTOs, Service Interfaces
│   │   ├── ASMP.Infrastructure/ # EF Core, JWT, Services
│   │   └── ASMP.Api/            # Web API + Endpoints
│   └── ASMP.sln
└── frontend/
    └── web/                 # Next.js 16 + React 19 + Tailwind 4
        ├── src/app/             # App Router pages
        ├── src/components/      # UI components
        ├── src/lib/             # API client, utils
        └── src/store/           # Zustand stores
```

## 🛠️ Stack

**Backend**
- ASP.NET Core 10 (Minimal APIs)
- Entity Framework Core 10 + SQLite
- JWT Bearer Authentication (PBKDF2 password hashing)
- Scalar UI (OpenAPI)
- Serilog (structured logging)

**Frontend**
- Next.js 16 (App Router + Turbopack)
- React 19
- TypeScript (strict)
- Tailwind CSS 4
- TanStack Query 5 (server state)
- Zustand (client state)
- Axios (HTTP client)
- shadcn/ui (custom components built on Radix UI)
- Sonner (toasts)
- Lucide Icons
- Cairo font (Arabic)
- Full RTL support

## 🚀 التشغيل

### Backend

```powershell
cd backend\src\ASMP.Api
$env:ASPNETCORE_ENVIRONMENT="Development"
dotnet run --no-launch-profile --urls "http://localhost:5050"
```

- API: <http://localhost:5050>
- Scalar UI: <http://localhost:5050/swagger>
- OpenAPI JSON: <http://localhost:5050/openapi/v1.json>
- Health: <http://localhost:5050/health>

### Frontend

```powershell
cd frontend\web
npm run dev
```

- Web: <http://localhost:3000>

## 👤 الحسابات التجريبية

| اسم المستخدم | كلمة المرور    | الدور           |
| ----------- | --------------- | --------------- |
| `admin`     | `Admin@123`    | مدير النظام     |
| `cashier`   | `Cashier@123`  | أمين الصندوق    |

## 📊 الميزات المنجزة

- ✅ مصادقة JWT آمنة (PBKDF2 + قفل حساب بعد 5 محاولات)
- ✅ إدارة العملاء (إضافة/تعديل/حذف ناعم/بحث/ترقيم صفحات)
- ✅ تطبيع أرقام الجوال السعودية (05X → +9665X)
- ✅ واجهة عربية كاملة (RTL + Cairo font)
- ✅ Dashboard مع KPIs
- ✅ Sidebar مع تجميع الميزات
- ✅ Toasts للتنبيهات
- ✅ Token persistence مع Zustand
- ✅ Auth Gate للصفحات المحمية
- ✅ ProblemDetails للأخطاء (RFC 7807)
- ✅ Audit fields + Soft Delete
- ✅ Strongly-typed Result<T> pattern

## 🗄️ قاعدة البيانات

- **النوع**: SQLite (لـ MVP)
- **الموقع**: `backend\src\ASMP.Api\asmp.db`
- **الإنشاء**: تلقائي عند تشغيل API لأول مرة (EnsureCreated + Seed)

لإعادة بناء قاعدة البيانات:
1. أوقف الـ API
2. احذف `asmp.db`
3. شغّل الـ API مرة أخرى

## 🔮 الخطوات التالية

1. ترقية SQLite → SQL Server للإنتاج (تعديل ConnectionString فقط)
2. إضافة EF Migrations بدل EnsureCreated
3. إضافة Modules: Vehicles, Inventory, POS, Sales, Accounting
4. إضافة Refresh Tokens + Logout
5. إضافة RBAC + Permissions
6. تحويل Next.js لـ PWA
7. إعداد Docker + CI/CD

## 📝 ملاحظات

- المشروع يستخدم .NET 10 (preview/RC)
- إذا لم يتوفر .NET 10، عدّل `<TargetFramework>net10.0</TargetFramework>` إلى `net9.0` في جميع ملفات `.csproj`
