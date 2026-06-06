/*
  006 — Sales + Purchases + Payments
*/
SET NOCOUNT ON;
GO

-- ─── Sales ──────────────────────────────────────────────────────────────────

CREATE TABLE sales.sales_invoices (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_si_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    invoice_number  NVARCHAR(30)    NOT NULL,
    invoice_type    TINYINT         NOT NULL CONSTRAINT DF_si_type DEFAULT 1, -- 1=Standard, 2=POS, 3=ServiceOrder
    status          TINYINT         NOT NULL CONSTRAINT DF_si_status DEFAULT 1,
    -- 1=Draft, 2=Posted, 3=PartiallyPaid, 4=Paid, 5=Void, 6=Returned
    customer_id     BIGINT          NULL,
    vehicle_id      BIGINT          NULL,
    service_order_id BIGINT         NULL,
    invoice_date    DATE            NOT NULL,
    due_date        DATE            NULL,
    subtotal        DECIMAL(19,4)   NOT NULL CONSTRAINT DF_si_sub DEFAULT 0,
    discount_amount DECIMAL(19,4)   NOT NULL CONSTRAINT DF_si_discount DEFAULT 0,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_si_tax DEFAULT 0,
    grand_total     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_si_grand DEFAULT 0,
    paid_amount     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_si_paid DEFAULT 0,
    balance_due     AS (grand_total - paid_amount),
    payment_status  TINYINT         NOT NULL CONSTRAINT DF_si_pay_status DEFAULT 1, -- 1=Unpaid, 2=Partial, 3=Paid
    notes           NVARCHAR(1000)  NULL,
    -- ZATCA e-invoicing (Phase-2)
    zatca_uuid      UNIQUEIDENTIFIER NULL,
    zatca_hash      NVARCHAR(512)   NULL,
    zatca_qr_tlv    NVARCHAR(MAX)   NULL,
    zatca_reported_at DATETIME2(3)  NULL,
    posted_at       DATETIME2(3)    NULL,
    voided_at       DATETIME2(3)    NULL,
    voided_by       BIGINT          NULL,
    void_reason     NVARCHAR(500)   NULL,
    journal_entry_id BIGINT         NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_si_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_sales_invoices PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_si_public_id UNIQUE (public_id),
    CONSTRAINT UX_si_number UNIQUE (branch_id, invoice_number),
    CONSTRAINT FK_si_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_si_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_si_vehicle FOREIGN KEY (vehicle_id) REFERENCES vehicles.vehicles(id),
    CONSTRAINT FK_si_so FOREIGN KEY (service_order_id) REFERENCES workshop.service_orders(id),
    CONSTRAINT FK_si_created_by FOREIGN KEY (created_by) REFERENCES auth.users(id)
);
GO

ALTER TABLE workshop.service_orders
    ADD CONSTRAINT FK_so_sales_invoice FOREIGN KEY (sales_invoice_id) REFERENCES sales.sales_invoices(id);
GO

CREATE TABLE sales.sales_invoice_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    invoice_id      BIGINT          NOT NULL,
    line_number     INT             NOT NULL,
    product_id      BIGINT          NULL,
    description     NVARCHAR(500)   NOT NULL,
    quantity        DECIMAL(19,4)   NOT NULL,
    unit_price      DECIMAL(19,4)   NOT NULL,
    discount_amount DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sil_discount DEFAULT 0,
    tax_rate        DECIMAL(5,2)    NOT NULL CONSTRAINT DF_sil_tax_rate DEFAULT 15.00,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sil_tax DEFAULT 0,
    line_total      DECIMAL(19,4)   NOT NULL,
    cost_amount     DECIMAL(19,4)   NULL,          -- COGS at sale time
    inventory_ledger_id BIGINT      NULL,
    CONSTRAINT PK_sales_invoice_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_sil_invoice FOREIGN KEY (invoice_id) REFERENCES sales.sales_invoices(id),
    CONSTRAINT FK_sil_product FOREIGN KEY (product_id) REFERENCES products.products(id),
    CONSTRAINT UX_sil_invoice_line UNIQUE (invoice_id, line_number)
);
GO

CREATE TABLE sales.sales_returns (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_sr_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    return_number   NVARCHAR(30)    NOT NULL,
    original_invoice_id BIGINT      NOT NULL,
    return_date     DATE            NOT NULL,
    reason          NVARCHAR(500)   NULL,
    subtotal        DECIMAL(19,4)   NOT NULL,
    tax_amount      DECIMAL(19,4)   NOT NULL,
    grand_total     DECIMAL(19,4)   NOT NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_sr_status DEFAULT 1,
    journal_entry_id BIGINT         NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_sr_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    CONSTRAINT PK_sales_returns PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_sr_public_id UNIQUE (public_id),
    CONSTRAINT UX_sr_number UNIQUE (branch_id, return_number),
    CONSTRAINT FK_sr_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_sr_invoice FOREIGN KEY (original_invoice_id) REFERENCES sales.sales_invoices(id)
);
GO

CREATE TABLE sales.sales_return_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    return_id       BIGINT          NOT NULL,
    original_line_id BIGINT         NOT NULL,
    product_id      BIGINT          NULL,
    quantity        DECIMAL(19,4)   NOT NULL,
    unit_price      DECIMAL(19,4)   NOT NULL,
    tax_amount      DECIMAL(19,4)   NOT NULL,
    line_total      DECIMAL(19,4)   NOT NULL,
    inventory_ledger_id BIGINT      NULL,
    CONSTRAINT PK_sales_return_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_srl_return FOREIGN KEY (return_id) REFERENCES sales.sales_returns(id),
    CONSTRAINT FK_srl_orig_line FOREIGN KEY (original_line_id) REFERENCES sales.sales_invoice_lines(id)
);
GO

-- ─── Purchases ──────────────────────────────────────────────────────────────

CREATE TABLE purchases.suppliers (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_sup_public_id DEFAULT NEWSEQUENTIALID(),
    code            NVARCHAR(30)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    contact_person  NVARCHAR(200)   NULL,
    phone           NVARCHAR(30)    NULL,
    email           NVARCHAR(200)   NULL,
    tax_number      NVARCHAR(50)    NULL,
    payment_terms_days INT          NOT NULL CONSTRAINT DF_sup_terms DEFAULT 30,
    notes           NVARCHAR(1000)  NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_sup_active DEFAULT 1,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_sup_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NULL,
    updated_at      DATETIME2(3)    NULL,
    is_deleted      BIT             NOT NULL CONSTRAINT DF_sup_deleted DEFAULT 0,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_suppliers PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_sup_public_id UNIQUE (public_id),
    CONSTRAINT UX_sup_code UNIQUE (code)
);
GO

CREATE TABLE purchases.supplier_branch_accounts (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    supplier_id     BIGINT          NOT NULL,
    branch_id       BIGINT          NOT NULL,
    balance         DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sba_balance DEFAULT 0, -- positive = we owe supplier
    credit_limit    DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sba_credit DEFAULT 0,
    CONSTRAINT PK_supplier_branch_accounts PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_sba_supplier FOREIGN KEY (supplier_id) REFERENCES purchases.suppliers(id),
    CONSTRAINT FK_sba_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT UX_sba_supplier_branch UNIQUE (supplier_id, branch_id)
);
GO

CREATE TABLE purchases.purchase_invoices (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_pi_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    supplier_id     BIGINT          NOT NULL,
    invoice_number  NVARCHAR(30)    NOT NULL,      -- internal number
    supplier_invoice_number NVARCHAR(50) NULL,      -- supplier's invoice ref
    invoice_date    DATE            NOT NULL,
    due_date        DATE            NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_pi_status DEFAULT 1,
    -- 1=Draft, 2=Posted, 3=PartiallyPaid, 4=Paid, 5=Void
    subtotal        DECIMAL(19,4)   NOT NULL CONSTRAINT DF_pi_sub DEFAULT 0,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_pi_tax DEFAULT 0,
    grand_total     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_pi_grand DEFAULT 0,
    paid_amount     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_pi_paid DEFAULT 0,
    attachment_url  NVARCHAR(500)   NULL,
    notes           NVARCHAR(1000)  NULL,
    posted_at       DATETIME2(3)    NULL,
    journal_entry_id BIGINT         NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_pi_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_purchase_invoices PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_pi_public_id UNIQUE (public_id),
    CONSTRAINT UX_pi_number UNIQUE (branch_id, invoice_number),
    CONSTRAINT FK_pi_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_pi_supplier FOREIGN KEY (supplier_id) REFERENCES purchases.suppliers(id)
);
GO

CREATE TABLE purchases.purchase_invoice_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    invoice_id      BIGINT          NOT NULL,
    line_number     INT             NOT NULL,
    product_id      BIGINT          NOT NULL,
    quantity        DECIMAL(19,4)   NOT NULL,
    unit_cost       DECIMAL(19,4)   NOT NULL,
    tax_rate        DECIMAL(5,2)    NOT NULL CONSTRAINT DF_pil_tax_rate DEFAULT 15.00,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_pil_tax DEFAULT 0,
    line_total      DECIMAL(19,4)   NOT NULL,
    inventory_ledger_id BIGINT      NULL,
    CONSTRAINT PK_purchase_invoice_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_pil_invoice FOREIGN KEY (invoice_id) REFERENCES purchases.purchase_invoices(id),
    CONSTRAINT FK_pil_product FOREIGN KEY (product_id) REFERENCES products.products(id),
    CONSTRAINT UX_pil_invoice_line UNIQUE (invoice_id, line_number)
);
GO

-- ─── Payments (unified) ─────────────────────────────────────────────────────

CREATE TABLE payments.payment_methods (
    id              TINYINT         NOT NULL,
    code            NVARCHAR(30)    NOT NULL,
    name            NVARCHAR(100)   NOT NULL,
    name_ar         NVARCHAR(100)   NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_pm_active DEFAULT 1,
    requires_reference BIT           NOT NULL CONSTRAINT DF_pm_ref DEFAULT 0,
    CONSTRAINT PK_payment_methods PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_pm_code UNIQUE (code)
);
GO

INSERT INTO payments.payment_methods (id, code, name, name_ar, requires_reference) VALUES
(1, 'Cash',       'Cash',           N'نقدي',           0),
(2, 'Card',       'Credit/Debit Card', N'بطاقة',       1),
(3, 'BankTransfer','Bank Transfer', N'تحويل بنكي',     1),
(4, 'Cheque',     'Cheque',         N'شيك',            1),
(5, 'Credit',     'On Account',     N'آجل',            0),
(6, 'Mada',       'Mada',           N'مدى',            1);
GO

CREATE TABLE payments.payments (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_pay_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    payment_number  NVARCHAR(30)    NOT NULL,
    payment_type    TINYINT         NOT NULL,      -- 1=CustomerReceipt, 2=SupplierPayment, 3=ExpensePayment
    payment_method_id TINYINT       NOT NULL,
    payment_date    DATE            NOT NULL,
    amount          DECIMAL(19,4)   NOT NULL,
    reference_number NVARCHAR(100)  NULL,          -- card auth, transfer ref, cheque no
    customer_id     BIGINT          NULL,
    supplier_id     BIGINT          NULL,
    notes           NVARCHAR(500)   NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_pay_status DEFAULT 1, -- 1=Completed, 2=Void
    journal_entry_id BIGINT         NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_pay_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_payments PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_pay_public_id UNIQUE (public_id),
    CONSTRAINT UX_pay_number UNIQUE (branch_id, payment_number),
    CONSTRAINT FK_pay_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_pay_method FOREIGN KEY (payment_method_id) REFERENCES payments.payment_methods(id),
    CONSTRAINT FK_pay_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_pay_supplier FOREIGN KEY (supplier_id) REFERENCES purchases.suppliers(id),
    CONSTRAINT CK_pay_amount CHECK (amount > 0)
);
GO

CREATE TABLE payments.payment_allocations (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    payment_id      BIGINT          NOT NULL,
    document_type   NVARCHAR(50)    NOT NULL,      -- sales_invoice, purchase_invoice
    document_id     BIGINT          NOT NULL,
    allocated_amount DECIMAL(19,4)  NOT NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_pa_created DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_payment_allocations PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_pa_payment FOREIGN KEY (payment_id) REFERENCES payments.payments(id),
    CONSTRAINT CK_pa_amount CHECK (allocated_amount > 0)
);
GO

-- Sales & purchase indexes
CREATE INDEX ix_si_branch_date_status ON sales.sales_invoices (branch_id, invoice_date DESC, status)
    INCLUDE (customer_id, grand_total, payment_status);
CREATE INDEX ix_si_customer ON sales.sales_invoices (customer_id, invoice_date DESC);
CREATE INDEX ix_si_so ON sales.sales_invoices (service_order_id) WHERE service_order_id IS NOT NULL;
CREATE INDEX ix_sil_invoice ON sales.sales_invoice_lines (invoice_id, line_number);
CREATE INDEX ix_si_zatca ON sales.sales_invoices (zatca_uuid) WHERE zatca_uuid IS NOT NULL;

CREATE INDEX ix_pi_branch_date ON purchases.purchase_invoices (branch_id, invoice_date DESC, status)
    INCLUDE (supplier_id, grand_total);
CREATE INDEX ix_pi_supplier ON purchases.purchase_invoices (supplier_id, invoice_date DESC);
CREATE INDEX ix_suppliers_name ON purchases.suppliers (name) WHERE is_deleted = 0;

CREATE INDEX ix_payments_branch_date ON payments.payments (branch_id, payment_date DESC, payment_type);
CREATE INDEX ix_payments_customer ON payments.payments (customer_id) WHERE customer_id IS NOT NULL;
CREATE INDEX ix_payments_supplier ON payments.payments (supplier_id) WHERE supplier_id IS NOT NULL;
CREATE INDEX ix_pa_document ON payments.payment_allocations (document_type, document_id);
GO

PRINT '006-sales-purchases-payments.sql completed.';
GO
