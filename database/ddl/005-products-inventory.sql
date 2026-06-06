/*
  005 — Products + Inventory Ledger
  Ledger = append-only source of truth; stock = rebuildable projection
*/
SET NOCOUNT ON;
GO

CREATE TABLE products.categories (
    id              INT             IDENTITY(1,1) NOT NULL,
    parent_id       INT             NULL,
    code            NVARCHAR(50)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_cat_active DEFAULT 1,
    sort_order      INT             NOT NULL CONSTRAINT DF_cat_sort DEFAULT 0,
    CONSTRAINT PK_categories PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_categories_code UNIQUE (code),
    CONSTRAINT FK_categories_parent FOREIGN KEY (parent_id) REFERENCES products.categories(id)
);
GO

CREATE TABLE products.products (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_products_public_id DEFAULT NEWSEQUENTIALID(),
    sku             NVARCHAR(50)    NOT NULL,
    barcode         NVARCHAR(50)    NULL,
    name            NVARCHAR(300)   NOT NULL,
    name_ar         NVARCHAR(300)   NULL,
    category_id     INT             NULL,
    product_type    TINYINT         NOT NULL,      -- 1=Part, 2=Consumable, 3=Service/Labor
    unit_of_measure NVARCHAR(20)    NOT NULL CONSTRAINT DF_prod_uom DEFAULT N'PCS',
    cost_price      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_prod_cost DEFAULT 0,
    sell_price      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_prod_sell DEFAULT 0,
    tax_rate        DECIMAL(5,2)    NOT NULL CONSTRAINT DF_prod_tax DEFAULT 15.00,
    min_stock_level DECIMAL(19,4)   NOT NULL CONSTRAINT DF_prod_min DEFAULT 0,
    max_stock_level DECIMAL(19,4)   NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_prod_active DEFAULT 1,
    is_stock_tracked BIT            NOT NULL CONSTRAINT DF_prod_tracked DEFAULT 1,
    brand           NVARCHAR(100)   NULL,
    notes           NVARCHAR(1000)  NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_prod_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    is_deleted      BIT             NOT NULL CONSTRAINT DF_prod_deleted DEFAULT 0,
    deleted_at      DATETIME2(3)    NULL,
    deleted_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_products PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_products_public_id UNIQUE (public_id),
    CONSTRAINT UX_products_sku UNIQUE (sku),
    CONSTRAINT FK_products_category FOREIGN KEY (category_id) REFERENCES products.categories(id),
    CONSTRAINT CK_products_type CHECK (product_type IN (1, 2, 3))
);
GO

CREATE TABLE products.product_barcodes (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    product_id      BIGINT          NOT NULL,
    barcode         NVARCHAR(50)    NOT NULL,
    barcode_type    TINYINT         NOT NULL CONSTRAINT DF_pb_type DEFAULT 1, -- 1=EAN13, 2=Code128
    is_primary      BIT             NOT NULL CONSTRAINT DF_pb_primary DEFAULT 0,
    CONSTRAINT PK_product_barcodes PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_pb_product FOREIGN KEY (product_id) REFERENCES products.products(id),
    CONSTRAINT UX_pb_barcode UNIQUE (barcode)
);
GO

-- Add FK from service_order_lines → products
ALTER TABLE workshop.service_order_lines
    ADD CONSTRAINT FK_sol_product FOREIGN KEY (product_id) REFERENCES products.products(id);
GO

-- ─── Inventory Ledger (append-only, never UPDATE/DELETE) ────────────────────

CREATE TABLE inventory.inventory_ledger (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    branch_id       BIGINT          NOT NULL,
    product_id      BIGINT          NOT NULL,
    transaction_type TINYINT        NOT NULL,
    -- 1=PurchaseReceipt, 2=SaleIssue, 3=ServiceConsumption, 4=Adjustment+
    -- 5=Adjustment-, 6=TransferOut, 7=TransferIn, 8=ReturnToSupplier, 9=CustomerReturn
    reference_type  NVARCHAR(50)    NOT NULL,      -- purchase_invoice, sales_invoice, service_order…
    reference_id    BIGINT          NOT NULL,
    reference_line_id BIGINT        NULL,
    quantity_delta  DECIMAL(19,4)   NOT NULL,      -- signed: + in, - out
    unit_cost       DECIMAL(19,4)   NOT NULL,      -- WAC at transaction time
    total_cost      DECIMAL(19,4)   NOT NULL,
    quantity_after  DECIMAL(19,4)   NOT NULL,      -- running balance snapshot
    wac_after       DECIMAL(19,4)   NOT NULL,      -- WAC after transaction
    occurred_at     DATETIME2(3)    NOT NULL,
    notes           NVARCHAR(500)   NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_il_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    idempotency_key NVARCHAR(100)   NULL,          -- prevent duplicate postings
    CONSTRAINT PK_inventory_ledger PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_il_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_il_product FOREIGN KEY (product_id) REFERENCES products.products(id),
    CONSTRAINT FK_il_user FOREIGN KEY (created_by) REFERENCES auth.users(id),
    CONSTRAINT CK_il_qty_delta CHECK (quantity_delta <> 0)
);
GO

CREATE UNIQUE INDEX ux_il_idempotency ON inventory.inventory_ledger (idempotency_key)
    WHERE idempotency_key IS NOT NULL;
GO

-- ─── Stock Projection (rebuildable from ledger) ─────────────────────────────

CREATE TABLE inventory.inventory_stock (
    branch_id       BIGINT          NOT NULL,
    product_id      BIGINT          NOT NULL,
    quantity_on_hand DECIMAL(19,4)  NOT NULL CONSTRAINT DF_is_qty DEFAULT 0,
    weighted_avg_cost DECIMAL(19,4) NOT NULL CONSTRAINT DF_is_wac DEFAULT 0,
    reserved_quantity DECIMAL(19,4) NOT NULL CONSTRAINT DF_is_reserved DEFAULT 0,
    available_quantity AS (quantity_on_hand - reserved_quantity),
    last_movement_at DATETIME2(3)   NULL,
    last_ledger_id  BIGINT          NULL,
    updated_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_is_updated DEFAULT SYSUTCDATETIME(),
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_inventory_stock PRIMARY KEY CLUSTERED (branch_id, product_id),
    CONSTRAINT FK_is_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_is_product FOREIGN KEY (product_id) REFERENCES products.products(id),
    CONSTRAINT CK_is_qty CHECK (quantity_on_hand >= 0)
);
GO

CREATE TABLE inventory.stock_adjustments (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_sa_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    adjustment_number NVARCHAR(30)  NOT NULL,
    reason          TINYINT         NOT NULL,      -- 1=PhysicalCount, 2=Damage, 3=Expired, 4=Other
    status          TINYINT         NOT NULL CONSTRAINT DF_sa_status DEFAULT 1, -- 1=Draft, 2=Posted
    notes           NVARCHAR(1000)  NULL,
    posted_at       DATETIME2(3)    NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_sa_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    CONSTRAINT PK_stock_adjustments PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_sa_public_id UNIQUE (public_id),
    CONSTRAINT UX_sa_number UNIQUE (branch_id, adjustment_number),
    CONSTRAINT FK_sa_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_sa_user FOREIGN KEY (created_by) REFERENCES auth.users(id)
);
GO

CREATE TABLE inventory.stock_adjustment_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    adjustment_id   BIGINT          NOT NULL,
    product_id      BIGINT          NOT NULL,
    system_quantity DECIMAL(19,4)   NOT NULL,
    counted_quantity DECIMAL(19,4)  NOT NULL,
    quantity_delta  AS (counted_quantity - system_quantity),
    unit_cost       DECIMAL(19,4)   NOT NULL,
    ledger_id       BIGINT          NULL,
    CONSTRAINT PK_stock_adjustment_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_sal_adjustment FOREIGN KEY (adjustment_id) REFERENCES inventory.stock_adjustments(id),
    CONSTRAINT FK_sal_product FOREIGN KEY (product_id) REFERENCES products.products(id),
    CONSTRAINT FK_sal_ledger FOREIGN KEY (ledger_id) REFERENCES inventory.inventory_ledger(id)
);
GO

CREATE TABLE inventory.stock_transfers (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_st_public_id DEFAULT NEWSEQUENTIALID(),
    transfer_number NVARCHAR(30)    NOT NULL,
    from_branch_id  BIGINT          NOT NULL,
    to_branch_id    BIGINT          NOT NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_st_status DEFAULT 1, -- 1=Draft, 2=InTransit, 3=Received, 4=Cancelled
    shipped_at      DATETIME2(3)    NULL,
    received_at     DATETIME2(3)    NULL,
    notes           NVARCHAR(1000)  NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_st_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    CONSTRAINT PK_stock_transfers PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_st_public_id UNIQUE (public_id),
    CONSTRAINT UX_st_number UNIQUE (transfer_number),
    CONSTRAINT FK_st_from FOREIGN KEY (from_branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_st_to FOREIGN KEY (to_branch_id) REFERENCES branches.branches(id),
    CONSTRAINT CK_st_branches CHECK (from_branch_id <> to_branch_id)
);
GO

CREATE TABLE inventory.stock_transfer_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    transfer_id     BIGINT          NOT NULL,
    product_id      BIGINT          NOT NULL,
    quantity        DECIMAL(19,4)   NOT NULL,
    unit_cost       DECIMAL(19,4)   NOT NULL,
    out_ledger_id   BIGINT          NULL,
    in_ledger_id    BIGINT          NULL,
    CONSTRAINT PK_stock_transfer_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_stl_transfer FOREIGN KEY (transfer_id) REFERENCES inventory.stock_transfers(id),
    CONSTRAINT FK_stl_product FOREIGN KEY (product_id) REFERENCES products.products(id)
);
GO

-- Product & inventory indexes
CREATE INDEX ix_products_name ON products.products (name) WHERE is_deleted = 0;
CREATE INDEX ix_products_barcode ON products.products (barcode) WHERE is_deleted = 0 AND barcode IS NOT NULL;
CREATE INDEX ix_products_category ON products.products (category_id) WHERE is_deleted = 0;
CREATE INDEX ix_products_type ON products.products (product_type, is_active) WHERE is_deleted = 0;

CREATE INDEX ix_il_branch_product_date ON inventory.inventory_ledger (branch_id, product_id, occurred_at DESC);
CREATE INDEX ix_il_reference ON inventory.inventory_ledger (reference_type, reference_id);
CREATE INDEX ix_il_branch_date ON inventory.inventory_ledger (branch_id, occurred_at DESC)
    INCLUDE (product_id, quantity_delta, transaction_type);

CREATE INDEX ix_is_low_stock ON inventory.inventory_stock (branch_id, quantity_on_hand)
    WHERE quantity_on_hand > 0;
-- Filtered index for low stock alerts (join with products.min_stock_level in query)
CREATE INDEX ix_is_product ON inventory.inventory_stock (product_id) INCLUDE (branch_id, quantity_on_hand);
GO

PRINT '005-products-inventory.sql completed.';
GO
