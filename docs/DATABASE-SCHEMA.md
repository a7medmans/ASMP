# ASMP — Database Schema Reference

**SQL Server 2022 | Schema-per-Module | 55+ Tables | 15 Schemas**

DDL location: `database/ddl/` — run scripts `001` through `008` in order, or use `run-all.sql`.

---

## 1. Schema Map

| Schema | Module | Tables | Purpose |
|---|---|---|---|
| `branches` | Branches | 2 | Multi-location registry |
| `auth` | Authentication | 6 | Users, roles, permissions, tokens |
| `customers` | Customers | 4 | Customer master + branch balances |
| `vehicles` | Vehicles | 4 | Vehicle registry, makes/models, mileage |
| `workshop` | Visits + Service Orders | 12 | Check-in, SO, bays, inspections, labor |
| `products` | Products | 3 | Catalog, categories, barcodes |
| `inventory` | Inventory | 6 | Ledger (source of truth) + stock projection |
| `sales` | Sales | 4 | Invoices, lines, returns |
| `purchases` | Purchases | 4 | Suppliers, purchase invoices |
| `payments` | Payments | 3 | Unified payments + allocations |
| `expenses` | Expenses | 2 | Expense categories + records |
| `accounting` | Accounting | 6 | COA, journal entries, posting rules |
| `audit` | Audit | 1 | Immutable change log |
| `reports` | Reports | 5 | Pre-aggregated reporting tables |

---

## 2. ERD — High-Level Domain Relationships

```mermaid
erDiagram
    branches ||--o{ auth_user_branches : "has users"
    branches ||--o{ customers_customer_branch_accounts : "tracks balance"
    branches ||--o{ workshop_visits : "hosts"
    branches ||--o{ inventory_inventory_stock : "holds stock"
    branches ||--o{ sales_sales_invoices : "issues"
    branches ||--o{ accounting_journal_entries : "posts to"

    auth_users ||--o{ auth_user_branches : "assigned to"
    auth_roles ||--o{ auth_users : "defines"
    auth_roles ||--o{ auth_role_permissions : "grants"
    auth_permissions ||--o{ auth_role_permissions : "included in"

    customers ||--o{ customers_customer_branch_accounts : "balance per branch"
    customers ||--o{ vehicles : "owns"
    customers ||--o{ sales_sales_invoices : "billed to"
    customers ||--o{ payments : "pays"

    vehicles ||--o{ workshop_visits : "checked in"
    vehicles ||--o{ vehicles_mileage_logs : "tracks"

    workshop_visits ||--o{ workshop_service_orders : "generates"
    workshop_service_orders ||--o{ workshop_service_order_lines : "contains"
    workshop_bays ||--o{ workshop_service_orders : "assigned to"
    auth_users ||--o{ workshop_service_orders : "technician"

    products ||--o{ inventory_inventory_ledger : "movements"
    products ||--o{ inventory_inventory_stock : "on-hand qty"
    products ||--o{ sales_sales_invoice_lines : "sold as"
    products ||--o{ purchases_purchase_invoice_lines : "purchased as"

    sales_sales_invoices ||--o{ sales_sales_invoice_lines : "lines"
    sales_sales_invoices ||--o| workshop_service_orders : "from SO"
    sales_sales_invoices ||--o| accounting_journal_entries : "posts"

    purchases_suppliers ||--o{ purchases_purchase_invoices : "invoices from"
    purchases_purchase_invoices ||--o{ purchases_purchase_invoice_lines : "lines"

    payments ||--o{ payments_payment_allocations : "applied to"
    payments ||--o| accounting_journal_entries : "posts"

    accounting_chart_of_accounts ||--o{ accounting_journal_entry_lines : "debited/credited"
    accounting_journal_entries ||--o{ accounting_journal_entry_lines : "contains"
```

---

## 3. ERD — Core Operational Flow

```
Customer ──owns──► Vehicle ──check-in──► Visit ──creates──► Service Order
                                                              │
                              ┌───────────────────────────────┤
                              ▼                               ▼
                        SO Lines (Labor)              SO Lines (Parts)
                              │                               │
                              ▼                               ▼
                        Labor Timesheet              Inventory Ledger ──► Stock Projection
                              │
                              ▼
                        Sales Invoice ──► Payment ──► Journal Entry
                              │                               │
                              ▼                               ▼
                        ZATCA QR/Hash              General Ledger / Reports
```

---

## 4. ERD — Financial Posting Chain

```
┌─────────────────┐     ┌─────────────────┐     ┌─────────────────┐
│  Sales Invoice  │     │ Purchase Invoice│     │    Expense      │
│  (Posted)       │     │  (Posted)       │     │   (Posted)      │
└────────┬────────┘     └────────┬────────┘     └────────┬────────┘
         │                       │                       │
         ▼                       ▼                       ▼
┌─────────────────────────────────────────────────────────────────┐
│                    Posting Engine (App Layer)                    │
│         Reads posting_rules → generates balanced JE             │
└────────────────────────────┬────────────────────────────────────┘
                             ▼
              ┌──────────────────────────────┐
              │     journal_entries          │
              │  total_debit = total_credit  │
              └──────────────┬───────────────┘
                             ▼
              ┌──────────────────────────────┐
              │   journal_entry_lines        │
              │  Dr: Cash/AR/Inventory/COGS  │
              │  Cr: Revenue/AP/VAT/Tax      │
              └──────────────┬───────────────┘
                             ▼
              ┌──────────────────────────────┐
              │   reports.account_balances   │
              │   (nightly refresh)            │
              └──────────────────────────────┘
```

**Example — Sales Invoice posting (SAR 1,150 incl. 15% VAT on 1,000 subtotal):**

| Account | Debit | Credit |
|---|---|---|
| Cash / AR (1200) | 1,150.00 | |
| Sales Revenue (4100) | | 1,000.00 |
| VAT Payable (2200) | | 150.00 |
| COGS (5000) | 600.00 | |
| Inventory (1300) | | 600.00 |

---

## 5. Inventory Ledger Strategy

### Design: Append-Only Ledger + Rebuildable Projection

```
                    ┌─────────────────────────┐
  Purchase Invoice ─►│  inventory_ledger       │◄─ Service Order (part used)
  Sales Invoice   ─►│  (NEVER UPDATE/DELETE)  │◄─ Stock Adjustment
  Transfer        ─►│  append-only rows       │◄─ Stock Transfer
                    └───────────┬─────────────┘
                                │ projection (app layer or trigger)
                                ▼
                    ┌─────────────────────────┐
                    │  inventory_stock         │
                    │  PK (branch_id, product) │
                    │  quantity_on_hand        │
                    │  weighted_avg_cost (WAC) │
                    │  reserved_quantity       │
                    └─────────────────────────┘
```

### Weighted Average Cost (WAC) Formula

On **receipt** (purchase, transfer in, customer return):
```
new_wac = (existing_qty × existing_wac + incoming_qty × incoming_cost)
          ÷ (existing_qty + incoming_qty)
```

On **issue** (sale, service consumption, transfer out):
```
issue_cost = quantity × current_wac    (WAC unchanged on issue)
```

### Ledger Row Fields

| Field | Purpose |
|---|---|
| `quantity_delta` | Signed: positive = in, negative = out |
| `unit_cost` | Cost at transaction time |
| `quantity_after` | Running balance snapshot (audit) |
| `wac_after` | WAC after transaction (audit) |
| `idempotency_key` | Prevents duplicate postings |
| `reference_type` + `reference_id` | Links to source document |

### Rebuild Command (disaster recovery)

```sql
-- Rebuild inventory_stock from ledger (run in maintenance window)
TRUNCATE TABLE inventory.inventory_stock;
-- App service replays ledger per (branch_id, product_id) ordered by occurred_at
```

---

## 6. Multi-Branch Strategy

### Branch Scoping Matrix

| Entity | Scope | `branch_id` |
|---|---|---|
| Users | Org + branch assignment | via `user_branches` |
| Customers | **Org-level** master | none on customer |
| Customer balance | **Per branch** | `customer_branch_accounts.branch_id` |
| Vehicles | Org-level (follows customer) | none |
| Visits, SO, Invoices | **Branch-scoped** | required |
| Inventory stock | **Branch-scoped** | required |
| Suppliers | Org-level | none |
| Supplier balance | Per branch | `supplier_branch_accounts` |
| Journal entries | **Branch-scoped** | required |
| Reports | Per branch (+ consolidated for admin) | required |

### Query Pattern

```sql
-- All branch-scoped queries MUST filter by branch_id
SELECT * FROM sales.sales_invoices
WHERE branch_id = @BranchId
  AND invoice_date >= @FromDate
  AND status = 2;  -- Posted

-- Composite indexes always lead with branch_id
-- ix_si_branch_date_status (branch_id, invoice_date DESC, status)
```

---

## 7. Standard Column Template

Every operational table includes:

```sql
id              BIGINT IDENTITY(1,1)  PRIMARY KEY     -- internal only
public_id       UNIQUEIDENTIFIER    NOT NULL UNIQUE  -- API-facing
branch_id       BIGINT              NULL/NOT NULL    -- per scoping matrix
created_at      DATETIME2(3)        NOT NULL DEFAULT SYSUTCDATETIME()
created_by      BIGINT              NULL → auth.users(id)
updated_at      DATETIME2(3)        NULL
updated_by      BIGINT              NULL
is_deleted      BIT                 NOT NULL DEFAULT 0   -- soft delete
deleted_at      DATETIME2(3)        NULL
deleted_by      BIGINT              NULL
row_version     ROWVERSION          NOT NULL             -- optimistic concurrency
```

**Financial documents** (invoices, journal entries, payments): never hard-deleted; use `status = Void` + reversing entry.

---

## 8. Indexing Strategy

### Principles

1. **Lead with `branch_id`** on all branch-scoped tables
2. **Filter indexes** with `WHERE is_deleted = 0` on soft-deleted tables
3. **Covering indexes** for dashboard queries (`INCLUDE` columns)
4. **Unique filtered indexes** for business keys (plate, barcode) on active rows only
5. **Reporting indexes** on date + branch + status combinations

### Critical Indexes

| Index | Table | Purpose |
|---|---|---|
| `ix_si_branch_date_status` | sales_invoices | Daily sales report, dashboard |
| `ix_so_dashboard` | service_orders | Workshop kanban (bay + status) |
| `ix_il_branch_product_date` | inventory_ledger | Stock history, WAC rebuild |
| `ix_is_low_stock` | inventory_stock | Low stock alerts |
| `ix_customers_normalized_phone` | customers | Fast phone lookup (POS) |
| `ux_vehicles_plate_active` | vehicles | Plate search (unique, active only) |
| `ix_je_branch_date` | journal_entries | GL reports, trial balance |
| `ix_jel_account` | journal_entry_lines | Account statement |
| `ix_ae_entity` | audit_events | Entity change history |

### Future: Columnstore (high volume)

```sql
-- When inventory_ledger exceeds ~10M rows:
CREATE NONCLUSTERED COLUMNSTORE INDEX csi_il
    ON inventory.inventory_ledger
    (branch_id, product_id, transaction_type, occurred_at, quantity_delta, total_cost);
```

---

## 9. Module Detail — Key Tables

### Authentication

```
auth.roles ──► auth.users ──► auth.user_branches ──► branches.branches
                  │
                  └──► auth.refresh_tokens
auth.roles ──► auth.role_permissions ──► auth.permissions
```

### Customers + Vehicles

```
customers.customers (org-level)
    ├── customer_branch_accounts (balance per branch)
    ├── customer_notes
    └── customer_addresses
         └── vehicles.vehicles
                  └── vehicles.mileage_logs
```

### Workshop (scalability-ready)

```
workshop.bays (per branch, configurable count)
workshop.visits (check-in)
    ├── workshop.inspections ──► inspection_results
    └── workshop.service_orders
            ├── service_order_lines (labor + parts)
            ├── service_order_status_history
            └── labor_timesheets (per technician timer)
```

**Workshop scalability features:**
- Unlimited bays per branch (`workshop.bays`)
- Multiple SOs per visit
- Technician assignment + timesheet tracking
- Inspection templates (org or branch level)
- Customer approval workflow (`customer_approval_token`)
- Status history for SLA reporting

### Sales + ZATCA

```
sales.sales_invoices
    ├── zatca_uuid, zatca_hash, zatca_qr_tlv  (e-invoicing ready)
    ├── sales_invoice_lines
    └── sales_returns ──► sales_return_lines
```

---

## 10. Audit Strategy

`audit.audit_events` is **append-only** — no UPDATE/DELETE permissions for app user.

Captured on every write:
- Entity schema + table + ID
- Action (Created, Updated, Deleted, Posted, Voided)
- Old/new JSON snapshots
- User, branch, correlation ID, IP

Partition recommendation when > 50M rows:
```sql
-- Partition by occurred_at (monthly) on audit.audit_events
```

---

## 11. Reports Strategy

| Table | Refresh | Used For |
|---|---|---|
| `daily_sales_summary` | Nightly + on-demand | Dashboard KPIs, sales charts |
| `daily_workshop_summary` | Nightly | Workshop dashboard |
| `inventory_snapshot` | Nightly | Inventory valuation, low stock |
| `technician_performance` | Monthly | Performance reports |
| `account_balances` | Nightly | Trial balance, P&L |

Refresh via:
- `reports.usp_refresh_daily_sales` (included in DDL)
- SQL Agent job (nightly 02:00)
- App-triggered refresh after month-end close

---

## 12. Normalization Decisions

| Decision | Rationale |
|---|---|
| Customer org-level, balance per branch | Customer visits multiple branches; single identity |
| Supplier org-level, balance per branch | Same supplier serves all branches |
| Vehicle follows customer (no branch_id) | Vehicle belongs to customer, not branch |
| Product catalog org-level | Shared SKU/barcode across branches |
| Stock per branch | Physical inventory is location-specific |
| Unified `payments` table | One payment engine for customer/supplier/expense |
| `payment_allocations` join table | One payment → many invoices |
| Denormalized totals on invoices | Avoid SUM on every list query; validated on post |
| `inventory_stock` projection | O(1) stock lookup vs SUM(ledger) |
| Reference type + id (polymorphic FK) | Flexible document linking without 20 nullable FKs |

---

## 13. Deployment

```powershell
# Create database
sqlcmd -S localhost -Q "CREATE DATABASE ASMP"

# Run all scripts
cd D:\projects\asmp\database\ddl
sqlcmd -S localhost -d ASMP -i run-all.sql
```

### EF Core Migration Path (from current SQLite MVP)

1. Add `UseSqlServer(connectionString)` in `DependencyInjection.cs`
2. Generate initial migration from entities aligned to this schema
3. Run migration against SQL Server
4. Seed reference data (roles, payment methods, COA)

---

## 14. Table Count Summary

| Schema | Tables |
|---|---|
| branches | 2 |
| auth | 6 |
| customers | 4 |
| vehicles | 4 |
| workshop | 12 |
| products | 3 |
| inventory | 6 |
| sales | 4 |
| purchases | 4 |
| payments | 3 |
| expenses | 2 |
| accounting | 6 |
| audit | 1 |
| reports | 5 |
| **Total** | **62** |

---

*Schema version 1.0 — aligned with `docs/ARCHITECTURE.md`*
