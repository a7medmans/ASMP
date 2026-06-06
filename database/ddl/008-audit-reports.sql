/*
  008 — Audit + Reports (materialized views / reporting tables)
*/
SET NOCOUNT ON;
GO

-- ─── Audit (immutable event log) ────────────────────────────────────────────

CREATE TABLE audit.audit_events (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    occurred_at     DATETIME2(3)    NOT NULL CONSTRAINT DF_ae_occurred DEFAULT SYSUTCDATETIME(),
    branch_id       BIGINT          NULL,
    user_id         BIGINT          NULL,
    correlation_id  NVARCHAR(100)   NULL,
    entity_schema   NVARCHAR(50)    NOT NULL,
    entity_table    NVARCHAR(100)   NOT NULL,
    entity_id       BIGINT          NOT NULL,
    action          NVARCHAR(20)    NOT NULL,      -- Created, Updated, Deleted, Posted, Voided
    old_values      NVARCHAR(MAX)   NULL,          -- JSON snapshot
    new_values      NVARCHAR(MAX)   NULL,          -- JSON snapshot
    changed_fields  NVARCHAR(MAX)   NULL,          -- JSON array of field names
    ip_address      NVARCHAR(45)    NULL,
    user_agent      NVARCHAR(500)   NULL,
    CONSTRAINT PK_audit_events PRIMARY KEY CLUSTERED (id)
) ON [PRIMARY];
GO

-- Partition-ready: cluster on occurred_at for time-range queries
CREATE INDEX ix_ae_occurred ON audit.audit_events (occurred_at DESC)
    INCLUDE (entity_schema, entity_table, entity_id, action, user_id);
CREATE INDEX ix_ae_entity ON audit.audit_events (entity_schema, entity_table, entity_id, occurred_at DESC);
CREATE INDEX ix_ae_user ON audit.audit_events (user_id, occurred_at DESC) WHERE user_id IS NOT NULL;
CREATE INDEX ix_ae_branch ON audit.audit_events (branch_id, occurred_at DESC) WHERE branch_id IS NOT NULL;
CREATE INDEX ix_ae_correlation ON audit.audit_events (correlation_id) WHERE correlation_id IS NOT NULL;
GO

-- ─── Reports: pre-aggregated summaries (refreshed by SQL Agent / app job) ───

CREATE TABLE reports.daily_sales_summary (
    summary_date    DATE            NOT NULL,
    branch_id       BIGINT          NOT NULL,
    invoice_count   INT             NOT NULL CONSTRAINT DF_dss_count DEFAULT 0,
    gross_sales     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_dss_gross DEFAULT 0,
    discount_total  DECIMAL(19,4)   NOT NULL CONSTRAINT DF_dss_disc DEFAULT 0,
    tax_total       DECIMAL(19,4)   NOT NULL CONSTRAINT DF_dss_tax DEFAULT 0,
    net_sales       DECIMAL(19,4)   NOT NULL CONSTRAINT DF_dss_net DEFAULT 0,
    cogs_total      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_dss_cogs DEFAULT 0,
    returns_total   DECIMAL(19,4)   NOT NULL CONSTRAINT DF_dss_ret DEFAULT 0,
    pos_count       INT             NOT NULL CONSTRAINT DF_dss_pos DEFAULT 0,
    service_count   INT             NOT NULL CONSTRAINT DF_dss_svc DEFAULT 0,
    refreshed_at    DATETIME2(3)    NOT NULL CONSTRAINT DF_dss_refreshed DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_daily_sales_summary PRIMARY KEY CLUSTERED (summary_date, branch_id),
    CONSTRAINT FK_dss_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id)
);
GO

CREATE TABLE reports.daily_workshop_summary (
    summary_date    DATE            NOT NULL,
    branch_id       BIGINT          NOT NULL,
    visits_count    INT             NOT NULL DEFAULT 0,
    service_orders_opened INT       NOT NULL DEFAULT 0,
    service_orders_completed INT    NOT NULL DEFAULT 0,
    avg_completion_hours DECIMAL(8,2) NULL,
    labor_revenue   DECIMAL(19,4)   NOT NULL DEFAULT 0,
    parts_revenue   DECIMAL(19,4)   NOT NULL DEFAULT 0,
    technician_count INT            NOT NULL DEFAULT 0,
    refreshed_at    DATETIME2(3)    NOT NULL CONSTRAINT DF_dws_refreshed DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_daily_workshop_summary PRIMARY KEY CLUSTERED (summary_date, branch_id),
    CONSTRAINT FK_dws_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id)
);
GO

CREATE TABLE reports.inventory_snapshot (
    snapshot_date   DATE            NOT NULL,
    branch_id       BIGINT          NOT NULL,
    product_id      BIGINT          NOT NULL,
    quantity_on_hand DECIMAL(19,4)  NOT NULL,
    weighted_avg_cost DECIMAL(19,4) NOT NULL,
    stock_value     AS (quantity_on_hand * weighted_avg_cost),
    is_below_min    BIT             NOT NULL DEFAULT 0,
    refreshed_at    DATETIME2(3)    NOT NULL CONSTRAINT DF_isnap_refreshed DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_inventory_snapshot PRIMARY KEY CLUSTERED (snapshot_date, branch_id, product_id),
    CONSTRAINT FK_isnap_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_isnap_product FOREIGN KEY (product_id) REFERENCES products.products(id)
);
GO

CREATE TABLE reports.technician_performance (
    summary_month   DATE            NOT NULL,      -- first day of month
    branch_id       BIGINT          NOT NULL,
    technician_id   BIGINT          NOT NULL,
    orders_completed INT            NOT NULL DEFAULT 0,
    labor_hours     DECIMAL(10,2)   NOT NULL DEFAULT 0,
    labor_revenue   DECIMAL(19,4)   NOT NULL DEFAULT 0,
    parts_revenue   DECIMAL(19,4)   NOT NULL DEFAULT 0,
    avg_order_value DECIMAL(19,4)   NULL,
    refreshed_at    DATETIME2(3)    NOT NULL CONSTRAINT DF_tp_refreshed DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_technician_performance PRIMARY KEY CLUSTERED (summary_month, branch_id, technician_id),
    CONSTRAINT FK_tp_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_tp_technician FOREIGN KEY (technician_id) REFERENCES auth.users(id)
);
GO

CREATE TABLE reports.account_balances (
    as_of_date      DATE            NOT NULL,
    branch_id       BIGINT          NOT NULL,
    account_id      BIGINT          NOT NULL,
    debit_total     DECIMAL(19,4)   NOT NULL DEFAULT 0,
    credit_total    DECIMAL(19,4)   NOT NULL DEFAULT 0,
    balance         DECIMAL(19,4)   NOT NULL DEFAULT 0,
    refreshed_at    DATETIME2(3)    NOT NULL CONSTRAINT DF_ab_refreshed DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_account_balances PRIMARY KEY CLUSTERED (as_of_date, branch_id, account_id),
    CONSTRAINT FK_ab_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_ab_account FOREIGN KEY (account_id) REFERENCES accounting.chart_of_accounts(id)
);
GO

-- Reporting indexes on source tables (supplement module indexes)
CREATE INDEX ix_dss_branch_date ON reports.daily_sales_summary (branch_id, summary_date DESC);
CREATE INDEX ix_isnap_low_stock ON reports.inventory_snapshot (branch_id, is_below_min, snapshot_date DESC)
    WHERE is_below_min = 1;
CREATE INDEX ix_tp_technician ON reports.technician_performance (technician_id, summary_month DESC);
GO

-- ─── Refresh procedures (called by SQL Agent nightly + on-demand) ───────────

CREATE OR ALTER PROCEDURE reports.usp_refresh_daily_sales
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @FromDate = ISNULL(@FromDate, DATEADD(DAY, -7, CAST(SYSUTCDATETIME() AS DATE)));
    SET @ToDate   = ISNULL(@ToDate, CAST(SYSUTCDATETIME() AS DATE));

    MERGE reports.daily_sales_summary AS tgt
    USING (
        SELECT
            si.invoice_date AS summary_date,
            si.branch_id,
            COUNT(*) AS invoice_count,
            SUM(si.subtotal) AS gross_sales,
            SUM(si.discount_amount) AS discount_total,
            SUM(si.tax_amount) AS tax_total,
            SUM(si.grand_total) AS net_sales,
            SUM(ISNULL(sil_cogs.cogs, 0)) AS cogs_total,
            0 AS returns_total,
            SUM(CASE WHEN si.invoice_type = 2 THEN 1 ELSE 0 END) AS pos_count,
            SUM(CASE WHEN si.invoice_type = 3 THEN 1 ELSE 0 END) AS service_count
        FROM sales.sales_invoices si
        OUTER APPLY (
            SELECT SUM(ISNULL(cost_amount, 0)) AS cogs
            FROM sales.sales_invoice_lines WHERE invoice_id = si.id
        ) sil_cogs
        WHERE si.status IN (2, 3, 4)
          AND si.invoice_date BETWEEN @FromDate AND @ToDate
        GROUP BY si.invoice_date, si.branch_id
    ) AS src
    ON tgt.summary_date = src.summary_date AND tgt.branch_id = src.branch_id
    WHEN MATCHED THEN UPDATE SET
        invoice_count = src.invoice_count, gross_sales = src.gross_sales,
        discount_total = src.discount_total, tax_total = src.tax_total,
        net_sales = src.net_sales, cogs_total = src.cogs_total,
        pos_count = src.pos_count, service_count = src.service_count,
        refreshed_at = SYSUTCDATETIME()
    WHEN NOT MATCHED THEN INSERT (
        summary_date, branch_id, invoice_count, gross_sales, discount_total,
        tax_total, net_sales, cogs_total, pos_count, service_count
    ) VALUES (
        src.summary_date, src.branch_id, src.invoice_count, src.gross_sales,
        src.discount_total, src.tax_total, src.net_sales, src.cogs_total,
        src.pos_count, src.service_count
    );
END;
GO

PRINT '008-audit-reports.sql completed.';
GO
