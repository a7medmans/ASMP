# ASMP — Enterprise Architecture Blueprint

**Automotive Service Management Platform**

| Property | Value |
|---|---|
| Version | 1.0 |
| Pattern | Modular Monolith |
| Backend | ASP.NET Core 9 Web API |
| Frontend | Next.js 15 App Router + TypeScript |
| Database | SQL Server 2022 |
| Deployment target | Windows VPS / Docker |

---

## 1. System Overview

```
┌─────────────────────────────────────────────────────────────────────┐
│                         CLIENTS                                     │
│   Browser (PWA)  │  Mobile Web  │  Thermal Printer  │  Admin Panel  │
└──────────────────────────────┬──────────────────────────────────────┘
                               │ HTTPS / JWT
┌──────────────────────────────▼──────────────────────────────────────┐
│                    NEXT.JS 15 (App Router)                            │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────────────┐  │
│  │ Features │  │  Shared  │  │  Widgets │  │  PWA (Serwist)   │  │
│  └──────────┘  └──────────┘  └──────────┘  └──────────────────┘  │
└──────────────────────────────┬──────────────────────────────────────┘
                               │ REST /api/v1
┌──────────────────────────────▼──────────────────────────────────────┐
│              ASP.NET CORE 9 — MODULAR MONOLITH                      │
│  ┌─────────────────────────────────────────────────────────────┐   │
│  │  ASMP.Api  (Minimal API Endpoints + Middleware + Auth)      │   │
│  └──────────────────────────┬──────────────────────────────────┘   │
│  ┌──────────────────────────▼──────────────────────────────────┐   │
│  │  ASMP.Application  (Use Cases, DTOs, Validators, CQRS)      │   │
│  └──────────────────────────┬──────────────────────────────────┘   │
│  ┌──────────────────────────▼──────────────────────────────────┐   │
│  │  ASMP.Domain  (Entities, Value Objects, Domain Events)      │   │
│  └──────────────────────────┬──────────────────────────────────┘   │
│  ┌──────────────────────────▼──────────────────────────────────┐   │
│  │  ASMP.Infrastructure  (EF Core, Dapper, External Services)  │   │
│  └──────────────────────────┬──────────────────────────────────┘   │
└──────────────────────────────┼──────────────────────────────────────┘
                               │
┌──────────────────────────────▼──────────────────────────────────────┐
│                      SQL SERVER 2022                                │
│  auth │ customers │ vehicles │ inventory │ sales │ accounting │ …  │
└─────────────────────────────────────────────────────────────────────┘
```

### Design Principles

1. **Modular Monolith** — one deployable unit, strict module boundaries, extractable later.
2. **Clean Architecture** — dependencies point inward; Domain has zero external deps.
3. **Feature-Sliced Design (FSD)** on frontend — features own their UI, hooks, and API calls.
4. **Schema-per-module** in SQL Server — logical isolation without microservice overhead.
5. **Branch-first** — every operational entity is branch-scoped by default.
6. **Audit everything** — who, when, what changed; soft delete, never hard delete financial data.

---

## 2. Repository Structure

```
asmp/
├── docs/
│   ├── ARCHITECTURE.md          ← this document
│   ├── ADR/                     ← Architecture Decision Records
│   └── api/                     ← OpenAPI exports
│
├── backend/
│   ├── ASMP.sln
│   ├── Directory.Build.props    ← shared MSBuild settings
│   ├── global.json              ← SDK pin
│   └── src/
│       ├── ASMP.Api/            ← HTTP host, endpoints, middleware
│       ├── ASMP.Application/    ← use cases, DTOs, interfaces
│       ├── ASMP.Domain/         ← entities, events, domain services
│       ├── ASMP.Infrastructure/ ← EF Core, auth, external adapters
│       └── Modules/             ← optional: per-module assemblies (Phase 2)
│           ├── ASMP.Modules.Auth/
│           ├── ASMP.Modules.Customers/
│           ├── ASMP.Modules.Vehicles/
│           ├── ASMP.Modules.Inventory/
│           ├── ASMP.Modules.Sales/
│           ├── ASMP.Modules.Purchases/
│           ├── ASMP.Modules.Accounting/
│           ├── ASMP.Modules.Workshop/
│           └── ASMP.Modules.Notifications/
│
├── frontend/
│   └── web/                     ← Next.js 15 app
│       ├── src/
│       │   ├── app/             ← App Router pages & layouts
│       │   ├── features/        ← feature modules (FSD)
│       │   ├── shared/          ← ui, lib, hooks, types
│       │   ├── widgets/         ← composite dashboard widgets
│       │   └── store/           ← Zustand global stores
│       ├── public/
│       │   ├── manifest.json
│       │   └── icons/
│       └── next.config.ts
│
├── database/
│   ├── migrations/              ← EF migrations (per module)
│   ├── seeds/                   ← reference data scripts
│   └── reports/                 ← materialized view DDL
│
├── docker/
│   ├── Dockerfile.api
│   ├── Dockerfile.web
│   └── docker-compose.yml
│
└── .github/
    └── workflows/
        ├── ci.yml
        └── deploy.yml
```

### Current MVP vs Target

| Layer | MVP (now) | Target |
|---|---|---|
| Backend projects | 4 shared projects | 4 core + 9 module assemblies |
| DB | SQLite | SQL Server, schema-per-module |
| Frontend | flat `components/` | FSD: `features/`, `shared/`, `widgets/` |
| Auth | JWT access token only | JWT + rotating refresh tokens |
| Branch support | none | global query filters + JWT claim |

---

## 3. Module Boundaries

Each module owns: **Domain entities**, **Application use cases**, **Infrastructure persistence**, **API endpoints**, **Frontend feature folder**.

Modules communicate only via:
- **Integration Events** (in-process, later message bus)
- **Read-model queries** (cross-module reads through Application interfaces, never direct DbContext access)
- **Shared Kernel** (`ASMP.Domain.Common`, `ASMP.Application.Common`)

```
┌─────────────┐     IntegrationEvent      ┌─────────────┐
│   Sales     │ ─── InvoicePosted ───────►│ Accounting  │
└─────────────┘                             └─────────────┘
       │                                           ▲
       │ StockDecreased                            │ JournalEntryCreated
       ▼                                           │
┌─────────────┐                             ┌─────────────┐
│  Inventory  │                             │  Purchases  │
└─────────────┘                             └─────────────┘
```

### Module Catalog

| Module | Schema | Responsibility | Depends On |
|---|---|---|---|
| **Auth** | `auth` | Users, roles, permissions, JWT, refresh tokens | — |
| **Branches** | `branches` | Branch registry, settings, fiscal calendar | Auth |
| **Customers** | `customers` | Customer CRUD, notes, balances | Branches |
| **Vehicles** | `vehicles` | Vehicle registry, VIN, mileage, oil schedule | Customers |
| **Inventory** | `inventory`, `products` | Products, stock ledger, WAC costing | Branches |
| **Sales** | `sales`, `payments` | Invoices, returns, ZATCA QR, receipts | Customers, Inventory |
| **Purchases** | `purchases` | Suppliers, PO, GRN, supplier balances | Inventory |
| **Accounting** | `accounting` | COA, journal entries, GL, posting engine | Sales, Purchases |
| **Workshop** | `workshop` | Service orders, bays, inspections, labor | Vehicles, Inventory |
| **Notifications** | `notifications` | WhatsApp, SMS, email, in-app, outbox | All (events) |
| **Reports** | `reports` | Materialized views, analytics, exports | All (read) |
| **Audit** | `audit` | Immutable audit log, change tracking | All (events) |

### Boundary Rules (enforced in code review + ESLint/Roslyn analyzers)

```
✅  Sales.Application → Inventory.Application (via IInventoryPostingService interface)
✅  Sales.Infrastructure → Sales.Domain
✅  Any module → ASMP.Domain.Common

❌  Sales.Infrastructure → Purchases.Infrastructure (direct DbContext)
❌  Sales.Domain → Inventory.Domain (direct entity reference)
❌  Frontend feature A → Frontend feature B internals (only via shared/ or public API)
```

---

## 4. Backend Layer Detail

### 4.1 ASMP.Domain

```
ASMP.Domain/
├── Common/
│   ├── Entity.cs              ← Id, PublicId (Guid)
│   ├── AggregateRoot.cs
│   ├── ValueObject.cs
│   ├── Result.cs              ← Result<T>, Error
│   ├── IAuditable.cs
│   ├── ISoftDelete.cs
│   ├── IBranchScoped.cs       ← BranchId
│   └── IHasDomainEvents.cs
├── Auth/
├── Customers/
├── Vehicles/
└── … (one folder per module)
```

**Rules:**
- No NuGet packages except `System.*`
- Entities use private setters + factory methods returning `Result<T>`
- Domain events raised inside aggregate methods
- Value objects for Phone, Money, PlateNumber, Vin

### 4.2 ASMP.Application

```
ASMP.Application/
├── Common/
│   ├── PagedRequest.cs
│   ├── PagedResult.cs
│   ├── ICommandHandler.cs     ← lightweight CQRS (no MediatR)
│   ├── IQueryHandler.cs
│   └── Pipeline/
│       └── ValidationBehavior.cs
├── Auth/
│   ├── IAuthService.cs
│   ├── AuthDtos.cs
│   └── LoginCommand.cs
├── Customers/
│   ├── ICustomerService.cs
│   ├── CustomerDtos.cs
│   └── Validators/
│       └── CreateCustomerValidator.cs
└── IntegrationEvents/
    ├── IIntegrationEvent.cs
    └── InvoicePostedEvent.cs
```

**Rules:**
- DTOs are `record` types, immutable
- Validators use FluentValidation
- Handlers return `Result<T>` — never throw for business errors
- No EF Core, no HTTP, no I/O — pure orchestration

### 4.3 ASMP.Infrastructure

```
ASMP.Infrastructure/
├── Persistence/
│   ├── AsmpDbContext.cs
│   ├── Configurations/        ← IEntityTypeConfiguration<T> per entity
│   ├── Interceptors/
│   │   ├── AuditInterceptor.cs
│   │   ├── BranchStampInterceptor.cs
│   │   └── SoftDeleteInterceptor.cs
│   └── Migrations/
├── Auth/
├── Customers/
├── Caching/
│   └── FusionCacheStore.cs
├── Messaging/
│   └── InProcessEventBus.cs
└── DependencyInjection.cs
```

### 4.4 ASMP.Api

```
ASMP.Api/
├── Endpoints/
│   ├── AuthEndpoints.cs       ← static class + MapGroup
│   ├── CustomersEndpoints.cs
│   └── ResultExtensions.cs    ← Result<T> → IResult (ProblemDetails)
├── Middleware/
│   ├── CorrelationIdMiddleware.cs
│   ├── ExceptionHandlingMiddleware.cs
│   └── BranchContextMiddleware.cs
├── Program.cs
└── appsettings.{Environment}.json
```

---

## 5. Frontend Structure (Feature-Sliced Design)

```
frontend/web/src/
├── app/                         ← Next.js App Router ONLY routing
│   ├── layout.tsx               ← root: providers, fonts, dir="rtl"
│   ├── (auth)/
│   │   └── login/page.tsx
│   ├── (app)/                   ← protected routes group
│   │   ├── layout.tsx           ← sidebar + header + AuthGate
│   │   ├── dashboard/page.tsx
│   │   ├── customers/
│   │   │   ├── page.tsx
│   │   │   └── [id]/page.tsx
│   │   ├── vehicles/page.tsx
│   │   ├── pos/page.tsx
│   │   └── …
│   ├── offline/page.tsx         ← PWA fallback
│   ├── manifest.ts
│   └── sw.ts                    ← Serwist service worker
│
├── features/                    ← business features (primary unit of work)
│   ├── auth/
│   │   ├── api/use-login.ts
│   │   ├── components/login-form.tsx
│   │   └── model/auth-schema.ts
│   ├── customers/
│   │   ├── api/
│   │   │   ├── use-customers.ts
│   │   │   └── use-customer-mutations.ts
│   │   ├── components/
│   │   │   ├── customers-table.tsx
│   │   │   └── customer-form-dialog.tsx
│   │   └── model/customer.types.ts
│   └── vehicles/
│       └── …
│
├── shared/                      ← zero business logic
│   ├── ui/                      ← shadcn/ui primitives
│   ├── components/              ← DataTable, PageShell, ConfirmDialog
│   ├── lib/
│   │   ├── api/client.ts        ← Axios instance + interceptors
│   │   └── utils.ts
│   └── hooks/
│       ├── use-debounce.ts
│       └── use-hotkey.ts
│
├── widgets/                     ← dashboard composites
│   ├── sidebar/
│   ├── kpi-grid/
│   └── notifications-bell/
│
└── store/
    ├── auth-store.ts
    └── branch-store.ts
```

### FSD Import Rules (enforced by `eslint-plugin-boundaries`)

```
app/       → features/, widgets/, shared/
features/  → shared/ only
widgets/   → features/, shared/
shared/    → shared/ only (no upward imports)
```

---

## 6. Naming Conventions

### 6.1 General

| Artifact | Convention | Example |
|---|---|---|
| Solution | `PascalCase` | `ASMP.sln` |
| Project | `ASMP.{Layer}` or `ASMP.Modules.{Name}` | `ASMP.Domain` |
| Namespace | matches folder path | `ASMP.Domain.Customers` |
| Interface | `I` prefix | `ICustomerService` |
| Async method | `{Verb}Async` suffix | `GetByIdAsync` |
| Cancellation | always last param | `CancellationToken ct` |
| Private field | `_camelCase` | `_dbContext` |
| Constant | `PascalCase` or `UPPER_SNAKE` | `MaxPageSize` |

### 6.2 Database (SQL Server)

| Element | Convention | Example |
|---|---|---|
| Schema | module name, lowercase | `customers`, `sales` |
| Table | `snake_case`, plural | `customers`, `sales_invoices` |
| Column | `snake_case` | `display_name`, `branch_id` |
| PK | `id` BIGINT IDENTITY | |
| Public ID | `public_id` UNIQUEIDENTIFIER | exposed in API, never internal `id` |
| FK | `{referenced_table_singular}_id` | `customer_id` |
| Index | `ix_{table}_{columns}` | `ix_customers_normalized_phone` |
| Unique | `ux_{table}_{columns}` | `ux_users_username` |
| Money | `DECIMAL(19,4)` | |
| Timestamps | `DATETIME2(3)` UTC | `created_at`, `updated_at` |
| Concurrency | `row_version ROWVERSION` | |
| Soft delete | `is_deleted BIT`, `deleted_at`, `deleted_by` | |

### 6.3 API

| Element | Convention | Example |
|---|---|---|
| Base path | `/api/v{version}` | `/api/v1` |
| Resource | plural kebab-case | `/customers`, `/sales-invoices` |
| Action | HTTP verb, no verbs in URL | `POST /customers`, not `/createCustomer` |
| Query params | camelCase | `?page=1&pageSize=20&sortBy=name` |
| Route param | camelCase | `/customers/{customerId}` |
| Header | `X-Correlation-Id`, `Authorization: Bearer` | |

### 6.4 Frontend

| Element | Convention | Example |
|---|---|---|
| Component file | `kebab-case.tsx` | `customer-form-dialog.tsx` |
| Component name | `PascalCase` | `CustomerFormDialog` |
| Hook | `use-{name}.ts` | `use-customers.ts` |
| Store | `{name}-store.ts` | `auth-store.ts` |
| Type/Interface | `PascalCase` | `CustomerListItem` |
| API function | `{resource}Api.{verb}` | `customersApi.list()` |
| Query key | `[module, action, ...params]` | `['customers', 'list', page]` |
| CSS | Tailwind utilities only; no custom CSS files per component | |

---

## 7. API Architecture

### 7.1 Request/Response Contract

**Success — direct payload (no wrapper for MVP; optional envelope for v2):**

```json
GET /api/v1/customers?page=1&pageSize=20

{
  "items": [...],
  "page": 1,
  "pageSize": 20,
  "totalItems": 142,
  "totalPages": 8,
  "hasNext": true,
  "hasPrevious": false
}
```

**Error — RFC 7807 ProblemDetails:**

```json
HTTP 400

{
  "type": "https://tools.ietf.org/html/rfc7807",
  "title": "Validation error",
  "status": 400,
  "detail": "اسم العميل مطلوب",
  "code": "Customer.NameRequired",
  "traceId": "00-abc123..."
}
```

### 7.2 Endpoint Pattern (Minimal API)

```csharp
// ASMP.Api/Endpoints/CustomersEndpoints.cs
internal static class CustomersEndpoints
{
    public static void MapCustomerEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/v1/customers")
                   .WithTags("Customers")
                   .RequireAuthorization();

        g.MapGet("", ListCustomers)
         .WithName("ListCustomers")
         .Produces<PagedResult<CustomerListItemDto>>();

        g.MapPost("", CreateCustomer)
         .RequireAuthorization("customers:create")
         .Produces<CustomerDetailDto>(StatusCodes.Status201Created)
         .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
```

### 7.3 Versioning Strategy

| Phase | Strategy |
|---|---|
| MVP | URL prefix `/api/v1` — breaking changes → `/api/v2` |
| Growth | Header `Api-Version: 2025-01-01` (date-based) alongside URL |
| Long-term | Sunset headers on deprecated versions |

### 7.4 Authentication Flow

```
Client                          API
  │── POST /auth/login ──────────►│  validate credentials
  │◄── { accessToken, expiresAt }─│  issue JWT (8h)
  │                               │
  │── GET /customers ─────────────►│  Authorization: Bearer {token}
  │   (Authorization header)      │  validate + extract claims
  │◄── 200 / 401 / 403 ──────────│
  │                               │
  │── POST /auth/refresh ────────►│  (Phase 2) rotate refresh token
  │◄── new accessToken ──────────│
```

**JWT Claims:**

```json
{
  "sub": "1",
  "name": "admin",
  "role": "Admin",
  "branch_id": "3",
  "permissions": ["customers:read", "customers:write", "sales:*"]
}
```

### 7.5 Pagination

| Style | Use Case |
|---|---|
| Offset (`page` + `pageSize`) | Admin lists < 10K rows |
| Keyset (`cursor` + `limit`) | High-volume: inventory ledger, audit log |

Default: `page=1`, `pageSize=20`, max `pageSize=100`.

---

## 8. DTO Strategy

### Principles

1. **Never expose domain entities** over HTTP.
2. **Separate read and write DTOs** — `CustomerListItemDto` vs `CreateCustomerRequest`.
3. **Records, not classes** — immutable by default.
4. **PublicId (Guid) in API**, internal `long Id` for DB joins only.
5. **No circular references** — flat DTOs only.
6. **Validation on Request DTOs** via FluentValidation, not on Response DTOs.

### DTO Naming Matrix

| Purpose | Suffix | Example |
|---|---|---|
| List item (summary) | `ListItemDto` | `CustomerListItemDto` |
| Detail (full) | `DetailDto` | `CustomerDetailDto` |
| Create body | `Request` / `CreateRequest` | `CreateCustomerRequest` |
| Update body | `UpdateRequest` | `UpdateCustomerRequest` |
| Stats/aggregate | `StatsDto`, `SummaryDto` | `CustomerStatsDto` |
| Command result | `{Action}Result` | `PostInvoiceResult` |

### Mapping

| Phase | Tool |
|---|---|
| MVP | Manual mapping in service layer (explicit, debuggable) |
| Scale | Mapperly source generators (`[Mapper]`) — zero reflection |

```csharp
// Explicit mapping — preferred for MVP
private static CustomerDetailDto Map(Customer c) => new(
    c.Id, c.PublicId, c.Type, c.DisplayName, …);
```

---

## 9. Error Handling Strategy

### Backend — Result Pattern (no exceptions for business logic)

```csharp
// Domain
public static Result<Customer> Create(…) {
    if (string.IsNullOrWhiteSpace(name))
        return Error.Validation("Customer.NameRequired", "اسم العميل مطلوب");
    return new Customer { … };
}

// API layer
app.MapPost("/customers", async (…) => {
    var result = await service.CreateAsync(request, ct);
    return result.ToCreated($"/api/v1/customers/{result.Value?.Id}");
});
```

### Error Taxonomy

| Kind | HTTP | Code prefix | Example |
|---|---|---|---|
| Validation | 400 | `{Module}.{Field}` | `Customer.NameRequired` |
| NotFound | 404 | `{Module}.NotFound` | `Customer.NotFound` |
| Conflict | 409 | `{Module}.{Conflict}` | `Customer.PhoneDuplicate` |
| Forbidden | 403 | `{Module}.Forbidden` | `Auth.InsufficientPermission` |
| Unauthorized | 401 | `Auth.*` | `Auth.InvalidCredentials` |
| Unhandled | 500 | `Internal.*` | Never expose stack trace in prod |

### Global Exception Middleware

```csharp
// Catches unhandled exceptions only (NullReference, DB timeout, etc.)
// Returns ProblemDetails with traceId
// Logs full exception with Serilog
// Redacts sensitive fields (password, token, connection string)
```

### Frontend — ApiError Class

```typescript
// lib/api/client.ts
export class ApiError extends Error {
  constructor(
    message: string,
    public status: number,
    public code: string,
  ) { super(message); }
}

// Usage in components
onError: (err: ApiError) => {
  if (err.code === 'Customer.PhoneDuplicate') toast.error('رقم الجوال مستخدم');
  else toast.error(err.message);
}
```

---

## 10. Logging Strategy

### Backend — Serilog

```json
// appsettings.Production.json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning",
        "Microsoft.EntityFrameworkCore.Database.Command": "Warning",
        "System": "Warning"
      }
    },
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId"],
    "Properties": {
      "Application": "ASMP.Api"
    }
  }
}
```

**Structured log fields (always):**

| Field | Source |
|---|---|
| `CorrelationId` | `X-Correlation-Id` header or generated |
| `UserId` | JWT `sub` claim |
| `BranchId` | JWT `branch_id` claim |
| `RequestPath` | ASP.NET Core |
| `ElapsedMs` | Serilog request logging |
| `StatusCode` | Response |

**Log levels by scenario:**

| Level | When |
|---|---|
| Debug | Development only — SQL params, handler internals |
| Information | Request completed, business events (invoice posted) |
| Warning | Validation failures, retry attempts, slow queries > 500ms |
| Error | Unhandled exceptions, external service failures |
| Fatal | App crash, DB unreachable |

**Redaction (Production):**

```
NEVER log: password, token, refresh_token, connection_string, tax_number
MASK: phone (last 4 digits), email (first char + domain)
```

### Frontend — Minimal, Privacy-Safe

```typescript
// Log to console in dev only
// Production: send Web Vitals + unhandled errors to /api/v1/telemetry
// Never log JWT tokens or PII to console in production
```

---

## 11. Multi-Branch Strategy

### Concept

Each workshop location (branch) operates independently but shares the same system instance. Data is isolated by `branch_id` at the database and application layer.

```
Organization
└── Branch (الرياض)     branch_id = 1
└── Branch (جدة)        branch_id = 2
└── Branch (الدمام)     branch_id = 3
```

### Database

```sql
-- Every operational table includes:
branch_id   BIGINT NOT NULL REFERENCES branches.branches(id),
-- Composite indexes always lead with branch_id:
CREATE INDEX ix_sales_invoices_branch_date
    ON sales.sales_invoices (branch_id, invoice_date DESC);
```

### Application Layer

```csharp
// 1. Interface
public interface IBranchContext {
    long BranchId { get; }
    bool IsGlobalAdmin { get; }  // can see all branches
}

// 2. JWT claim: "branch_id": "2"

// 3. EF Core global query filter (applied in DbContext)
modelBuilder.Entity<Customer>()
    .HasQueryFilter(c => c.BranchId == _branchContext.BranchId
                      || _branchContext.IsGlobalAdmin);

// 4. Interceptor stamps BranchId on insert
public class BranchStampInterceptor : SaveChangesInterceptor {
    // sets entity.BranchId = _branchContext.BranchId on Added
}
```

### Branch Switching (Frontend)

```typescript
// store/branch-store.ts
// Admin users see branch selector in header
// Switching branch → new API calls use X-Branch-Id header
// OR re-login with branch context (simpler for MVP)
```

### Cross-Branch Rules

| Scenario | Rule |
|---|---|
| Customer lookup | Shared across branches (org-level) OR branch-scoped — **decide per entity** |
| Inventory | Strictly branch-scoped |
| Financial reports | Branch-scoped; consolidated report for Admin only |
| User assignment | User belongs to one or more branches |
| Transfer stock | Explicit inter-branch transfer document |

---

## 12. Environment Strategy

### Configuration Layers (priority low → high)

```
appsettings.json                  ← defaults, safe values
appsettings.{Environment}.json  ← environment overrides
Environment variables           ← deployment-specific (ASMP__Jwt__SigningKey)
User Secrets (dev only)         ← dotnet user-secrets
Azure Key Vault / AWS SM (prod) ← secrets
```

### Environments

| Environment | Purpose | DB | Logging |
|---|---|---|---|
| `Development` | Local dev | SQLite or local SQL Server | Console + File, Debug |
| `Staging` | Pre-prod testing | SQL Server (staging) | File + Seq |
| `Production` | Live | SQL Server (prod, HA) | File + Seq + alerts |

### Frontend Environment Files

```
.env                    ← shared defaults (committed)
.env.local              ← local overrides (gitignored)
.env.production         ← production build vars (committed, no secrets)
```

```bash
# .env.production
NEXT_PUBLIC_API_BASE_URL=https://api.yourdomain.com
NEXT_PUBLIC_APP_NAME=ASMP
```

**Rule:** Only `NEXT_PUBLIC_*` vars are exposed to browser. Never put secrets in frontend env files.

### Secret Management

| Secret | Storage |
|---|---|
| JWT signing key | env var / Key Vault |
| SQL connection string | env var / Key Vault |
| WhatsApp API token | Key Vault |
| ZATCA certificate | encrypted file + Key Vault |

---

## 13. PWA Architecture

```
frontend/web/
├── src/app/
│   ├── manifest.ts              ← Web App Manifest (name, icons, theme)
│   ├── sw.ts                    ← Serwist service worker
│   └── offline/page.tsx         ← offline fallback UI
├── public/
│   ├── icons/                   ← 192, 512, maskable
│   └── splash/                  ← iOS splash screens
└── next.config.ts               ← @serwist/next plugin
```

### Caching Strategy

| Resource | Strategy | TTL |
|---|---|---|
| App shell (JS/CSS) | CacheFirst | until new SW version |
| API GET (lists) | NetworkFirst | 5 min stale-while-revalidate |
| API mutations | NetworkOnly | — |
| Static assets | CacheFirst | 30 days |
| Offline fallback | CacheFirst | permanent |

### Offline Capabilities (Phase 2)

- IndexedDB for pending POS transactions
- Background Sync API for retry on reconnect
- TanStack Query persistence (`@tanstack/query-sync-storage-persister`)

---

## 14. Coding Standards

### Backend (C#)

```csharp
// ✅ DO
public sealed class CustomerService(AsmpDbContext db) : ICustomerService
{
    public async Task<Result<CustomerDetailDto>> GetByIdAsync(long id, CancellationToken ct)
    {
        var customer = await db.Customers.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, ct);
        return customer is null
            ? Error.NotFound("Customer.NotFound", "العميل غير موجود")
            : Map(customer);
    }
}

// ❌ DON'T
public Customer GetCustomer(int id) {
    return _db.Customers.Find(id);  // no null check, exposes entity, sync
}
```

**Rules:**
- `async/await` everywhere for I/O; no `.Result` or `.Wait()`
- `AsNoTracking()` for all read queries
- Project to DTO in SQL (`.Select(c => new CustomerListItemDto(...))`) for lists
- `CancellationToken` on every async public method
- `sealed` classes unless designed for inheritance
- File-scoped namespaces
- Max method length: ~30 lines; extract private methods

### Frontend (TypeScript)

```typescript
// ✅ DO — typed API hook
export function useCustomers(params: CustomersListParams) {
  return useQuery({
    queryKey: ['customers', 'list', params],
    queryFn: () => customersApi.list(params),
  });
}

// ❌ DON'T — fetch in useEffect without cleanup
useEffect(() => {
  fetch('/api/customers').then(r => r.json()).then(setData);
}, []);
```

**Rules:**
- `"strict": true` in tsconfig
- No `any` — use `unknown` + type guards
- Server Components by default; `"use client"` only when needed
- All user-facing strings in Arabic (hardcoded for MVP; `next-intl` for i18n Phase 2)
- Forms: `react-hook-form` + `zod` schemas

---

## 15. Cross-Cutting Concerns

### Audit Trail

Every write operation records:
```json
{
  "entity_type": "Customer",
  "entity_id": 42,
  "action": "Updated",
  "user_id": 1,
  "branch_id": 2,
  "changes": { "display_name": { "old": "أحمد", "new": "أحمد محمد" } },
  "timestamp": "2026-05-20T10:00:00Z",
  "correlation_id": "abc-123"
}
```

### Caching (Phase 2)

| Data | Cache | TTL |
|---|---|---|
| Permissions per user | Redis / FusionCache | 5 min |
| Product catalog | Output cache | 1 min |
| Dashboard KPIs | Redis | 30 sec |
| Chart of Accounts | Memory | 1 hour |

### Health Checks

```
GET /health          → liveness (app running)
GET /health/ready    → readiness (DB connected, migrations applied)
```

---

## 16. Evolution Path

```
Phase 1 — MVP (current)
  Auth + Customers + Dashboard + RTL
  SQLite, single branch, JWT access token

Phase 2 — Core Operations
  Vehicles, Inventory, POS, Sales
  SQL Server, branch support, refresh tokens

Phase 3 — Financial
  Purchases, Accounting, ZATCA e-invoicing

Phase 4 — Workshop & Intelligence
  Service Orders, Reports, Notifications

Phase 5 — Production Hardening
  PWA offline, performance tuning, CI/CD, monitoring

Phase 6 — Scale (if needed)
  Extract hot modules to microservices
  Read replicas, Redis cluster, message bus (RabbitMQ/Kafka)
```

---

## 17. Architecture Decision Records (ADR)

Store in `docs/ADR/` — one file per decision:

```
docs/ADR/
├── 001-modular-monolith-over-microservices.md
├── 002-sqlite-for-mvp-sqlserver-for-production.md
├── 003-minimal-api-over-controllers.md
├── 004-result-pattern-over-exceptions.md
├── 005-manual-dto-mapping-over-automapper.md
└── 006-schema-per-module.md
```

**ADR Template:**

```markdown
# ADR-NNN: Title

## Status
Accepted | Superseded | Deprecated

## Context
What is the issue?

## Decision
What did we decide?

## Consequences
What are the trade-offs?
```

---

## 18. Quick Reference — Module → Endpoint Map (Target)

| Module | Base Route | Key Endpoints |
|---|---|---|
| Auth | `/api/v1/auth` | login, refresh, me, change-password |
| Customers | `/api/v1/customers` | CRUD, search, stats |
| Vehicles | `/api/v1/vehicles` | CRUD, search by plate, service history |
| Products | `/api/v1/products` | CRUD, barcode lookup |
| Inventory | `/api/v1/inventory` | stock levels, ledger, adjustments |
| POS | `/api/v1/pos` | checkout, hold, resume |
| Sales | `/api/v1/sales/invoices` | CRUD, post, return, print |
| Purchases | `/api/v1/purchases` | suppliers, invoices, payments |
| Accounting | `/api/v1/accounting` | COA, journal entries, reports |
| Workshop | `/api/v1/workshop` | service orders, inspections, bays |
| Reports | `/api/v1/reports` | dashboard, sales, inventory, financial |
| Notifications | `/api/v1/notifications` | preferences, in-app, templates |

---

*This document is the single source of truth for ASMP architecture. Update it when making structural decisions.*
