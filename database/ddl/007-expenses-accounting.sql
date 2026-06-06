/*
  007 — Expenses + Double-Entry Accounting
*/
SET NOCOUNT ON;
GO

-- ─── Expenses ───────────────────────────────────────────────────────────────

CREATE TABLE expenses.expense_categories (
    id              INT             IDENTITY(1,1) NOT NULL,
    code            NVARCHAR(50)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    account_id      BIGINT          NULL,          -- FK added after COA
    is_active       BIT             NOT NULL CONSTRAINT DF_ec_active DEFAULT 1,
    CONSTRAINT PK_expense_categories PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_ec_code UNIQUE (code)
);
GO

CREATE TABLE expenses.expenses (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_exp_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    expense_number  NVARCHAR(30)    NOT NULL,
    category_id     INT             NOT NULL,
    expense_date    DATE            NOT NULL,
    amount          DECIMAL(19,4)   NOT NULL,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_exp_tax DEFAULT 0,
    total_amount    AS (amount + tax_amount),
    description     NVARCHAR(500)   NOT NULL,
    vendor_name     NVARCHAR(200)   NULL,
    payment_method_id TINYINT       NULL,
    reference_number NVARCHAR(100)  NULL,
    attachment_url  NVARCHAR(500)   NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_exp_status DEFAULT 1, -- 1=Draft, 2=Posted, 3=Void
    journal_entry_id BIGINT         NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_exp_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_expenses PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_exp_public_id UNIQUE (public_id),
    CONSTRAINT UX_exp_number UNIQUE (branch_id, expense_number),
    CONSTRAINT FK_exp_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_exp_category FOREIGN KEY (category_id) REFERENCES expenses.expense_categories(id),
    CONSTRAINT FK_exp_pm FOREIGN KEY (payment_method_id) REFERENCES payments.payment_methods(id),
    CONSTRAINT CK_exp_amount CHECK (amount > 0)
);
GO

-- ─── Chart of Accounts ──────────────────────────────────────────────────────

CREATE TABLE accounting.account_types (
    id              TINYINT         NOT NULL,
    code            NVARCHAR(20)    NOT NULL,
    name            NVARCHAR(100)   NOT NULL,
    normal_balance  CHAR(1)         NOT NULL,      -- D=Debit, C=Credit
    sort_order      TINYINT         NOT NULL,
    CONSTRAINT PK_account_types PRIMARY KEY CLUSTERED (id),
    CONSTRAINT CK_at_balance CHECK (normal_balance IN ('D', 'C'))
);
GO

INSERT INTO accounting.account_types (id, code, name, normal_balance, sort_order) VALUES
(1, 'Asset',     'Assets',      'D', 1),
(2, 'Liability', 'Liabilities', 'C', 2),
(3, 'Equity',    'Equity',      'C', 3),
(4, 'Revenue',   'Revenue',     'C', 4),
(5, 'Expense',   'Expenses',    'D', 5),
(6, 'COGS',      'Cost of Goods Sold', 'D', 6);
GO

CREATE TABLE accounting.chart_of_accounts (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_coa_public_id DEFAULT NEWSEQUENTIALID(),
    account_code    NVARCHAR(20)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    account_type_id TINYINT         NOT NULL,
    parent_id       BIGINT          NULL,
    level           TINYINT         NOT NULL CONSTRAINT DF_coa_level DEFAULT 1,
    is_postable     BIT             NOT NULL CONSTRAINT DF_coa_postable DEFAULT 1,
    is_system       BIT             NOT NULL CONSTRAINT DF_coa_system DEFAULT 0,
    is_active       BIT             NOT NULL CONSTRAINT DF_coa_active DEFAULT 1,
    description     NVARCHAR(500)   NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_coa_created DEFAULT SYSUTCDATETIME(),
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_chart_of_accounts PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_coa_public_id UNIQUE (public_id),
    CONSTRAINT UX_coa_code UNIQUE (account_code),
    CONSTRAINT FK_coa_type FOREIGN KEY (account_type_id) REFERENCES accounting.account_types(id),
    CONSTRAINT FK_coa_parent FOREIGN KEY (parent_id) REFERENCES accounting.chart_of_accounts(id)
);
GO

ALTER TABLE expenses.expense_categories
    ADD CONSTRAINT FK_ec_account FOREIGN KEY (account_id) REFERENCES accounting.chart_of_accounts(id);
GO

CREATE TABLE accounting.fiscal_periods (
    id              INT             IDENTITY(1,1) NOT NULL,
    branch_id       BIGINT          NULL,          -- NULL = org-wide period
    name            NVARCHAR(100)   NOT NULL,
    start_date      DATE            NOT NULL,
    end_date        DATE            NOT NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_fp_status DEFAULT 1, -- 1=Open, 2=Closed
    closed_at       DATETIME2(3)    NULL,
    closed_by       BIGINT          NULL,
    CONSTRAINT PK_fiscal_periods PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_fp_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT CK_fp_dates CHECK (end_date >= start_date)
);
GO

CREATE TABLE accounting.journal_entries (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_je_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    entry_number    NVARCHAR(30)    NOT NULL,
    entry_date      DATE            NOT NULL,
    fiscal_period_id INT            NULL,
    description     NVARCHAR(500)   NOT NULL,
    reference_type  NVARCHAR(50)    NULL,          -- sales_invoice, purchase_invoice, expense, manual
    reference_id    BIGINT          NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_je_status DEFAULT 1, -- 1=Draft, 2=Posted, 3=Void
    total_debit     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_je_debit DEFAULT 0,
    total_credit    DECIMAL(19,4)   NOT NULL CONSTRAINT DF_je_credit DEFAULT 0,
    posted_at       DATETIME2(3)    NULL,
    posted_by       BIGINT          NULL,
    voided_at       DATETIME2(3)    NULL,
    voided_by       BIGINT          NULL,
    idempotency_key NVARCHAR(100)   NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_je_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_journal_entries PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_je_public_id UNIQUE (public_id),
    CONSTRAINT UX_je_number UNIQUE (branch_id, entry_number),
    CONSTRAINT FK_je_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_je_period FOREIGN KEY (fiscal_period_id) REFERENCES accounting.fiscal_periods(id),
    CONSTRAINT CK_je_balanced CHECK (total_debit = total_credit AND total_debit > 0)
);
GO

CREATE UNIQUE INDEX ux_je_idempotency ON accounting.journal_entries (idempotency_key)
    WHERE idempotency_key IS NOT NULL;
GO

CREATE TABLE accounting.journal_entry_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    journal_entry_id BIGINT         NOT NULL,
    line_number     INT             NOT NULL,
    account_id      BIGINT          NOT NULL,
    description     NVARCHAR(500)   NULL,
    debit_amount    DECIMAL(19,4)   NOT NULL CONSTRAINT DF_jel_debit DEFAULT 0,
    credit_amount   DECIMAL(19,4)   NOT NULL CONSTRAINT DF_jel_credit DEFAULT 0,
    customer_id     BIGINT          NULL,          -- sub-ledger reference
    supplier_id     BIGINT          NULL,
    CONSTRAINT PK_journal_entry_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_jel_je FOREIGN KEY (journal_entry_id) REFERENCES accounting.journal_entries(id),
    CONSTRAINT FK_jel_account FOREIGN KEY (account_id) REFERENCES accounting.chart_of_accounts(id),
    CONSTRAINT FK_jel_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_jel_supplier FOREIGN KEY (supplier_id) REFERENCES purchases.suppliers(id),
    CONSTRAINT UX_jel_entry_line UNIQUE (journal_entry_id, line_number),
    CONSTRAINT CK_jel_one_side CHECK (
        (debit_amount > 0 AND credit_amount = 0) OR
        (credit_amount > 0 AND debit_amount = 0)
    )
);
GO

CREATE TABLE accounting.posting_rules (
    id              INT             IDENTITY(1,1) NOT NULL,
    document_type   NVARCHAR(50)    NOT NULL,      -- sales_invoice, purchase_invoice, expense, payment
    line_type       NVARCHAR(50)    NULL,          -- subtotal, tax, cogs, discount…
    debit_account_id  BIGINT        NULL,
    credit_account_id BIGINT        NULL,
    description     NVARCHAR(200)   NOT NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_pr_active DEFAULT 1,
    priority        INT             NOT NULL CONSTRAINT DF_pr_priority DEFAULT 0,
    CONSTRAINT PK_posting_rules PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_pr_debit FOREIGN KEY (debit_account_id) REFERENCES accounting.chart_of_accounts(id),
    CONSTRAINT FK_pr_credit FOREIGN KEY (credit_account_id) REFERENCES accounting.chart_of_accounts(id)
);
GO

-- Add journal_entry FKs to source documents
ALTER TABLE sales.sales_invoices
    ADD CONSTRAINT FK_si_journal FOREIGN KEY (journal_entry_id) REFERENCES accounting.journal_entries(id);
ALTER TABLE purchases.purchase_invoices
    ADD CONSTRAINT FK_pi_journal FOREIGN KEY (journal_entry_id) REFERENCES accounting.journal_entries(id);
ALTER TABLE payments.payments
    ADD CONSTRAINT FK_pay_journal FOREIGN KEY (journal_entry_id) REFERENCES accounting.journal_entries(id);
ALTER TABLE expenses.expenses
    ADD CONSTRAINT FK_exp_journal FOREIGN KEY (journal_entry_id) REFERENCES accounting.journal_entries(id);
GO

-- Seed minimal Chart of Accounts
INSERT INTO accounting.chart_of_accounts (account_code, name, name_ar, account_type_id, is_system, is_postable) VALUES
('1000', 'Assets',              N'الأصول',           1, 1, 0),
('1100', 'Cash & Bank',         N'النقد والبنوك',    1, 1, 0),
('1110', 'Cash on Hand',        N'الصندوق',          1, 1, 1),
('1120', 'Bank Account',        N'الحساب البنكي',    1, 1, 1),
('1200', 'Accounts Receivable', N'ذمم العملاء',      1, 1, 1),
('1300', 'Inventory',           N'المخزون',          1, 1, 1),
('1400', 'VAT Receivable',      N'ض.ق.م مدينة',      1, 1, 1),
('2000', 'Liabilities',         N'الخصوم',           2, 1, 0),
('2100', 'Accounts Payable',    N'ذمم الموردين',     2, 1, 1),
('2200', 'VAT Payable',         N'ض.ق.م دائنة',      2, 1, 1),
('3000', 'Equity',              N'حقوق الملكية',     3, 1, 0),
('3100', 'Retained Earnings',   N'أرباح محتجزة',     3, 1, 1),
('4000', 'Revenue',             N'الإيرادات',        4, 1, 0),
('4100', 'Sales Revenue',       N'إيرادات المبيعات', 4, 1, 1),
('4200', 'Service Revenue',     N'إيرادات الخدمات',  4, 1, 1),
('5000', 'Cost of Goods Sold',  N'تكلفة البضاعة',    6, 1, 1),
('6000', 'Operating Expenses',  N'مصروفات تشغيل',    5, 1, 0),
('6100', 'General Expenses',    N'مصروفات عامة',     5, 1, 1);
GO

-- Accounting indexes
CREATE INDEX ix_coa_type ON accounting.chart_of_accounts (account_type_id, is_active);
CREATE INDEX ix_coa_parent ON accounting.chart_of_accounts (parent_id) WHERE parent_id IS NOT NULL;

CREATE INDEX ix_je_branch_date ON accounting.journal_entries (branch_id, entry_date DESC, status)
    INCLUDE (total_debit, reference_type, reference_id);
CREATE INDEX ix_je_reference ON accounting.journal_entries (reference_type, reference_id)
    WHERE reference_type IS NOT NULL;
CREATE INDEX ix_jel_account ON accounting.journal_entry_lines (account_id)
    INCLUDE (debit_amount, credit_amount, journal_entry_id);
CREATE INDEX ix_jel_je ON accounting.journal_entry_lines (journal_entry_id, line_number);

CREATE INDEX ix_exp_branch_date ON expenses.expenses (branch_id, expense_date DESC, status);
CREATE INDEX ix_fp_branch ON accounting.fiscal_periods (branch_id, start_date, end_date);
GO

PRINT '007-expenses-accounting.sql completed.';
GO
