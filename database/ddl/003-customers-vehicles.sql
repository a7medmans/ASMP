/*
  003 — Customers + Vehicles
*/
SET NOCOUNT ON;
GO

-- ─── Customers (org-level; balances per branch) ─────────────────────────────

CREATE TABLE customers.customers (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_customers_public_id DEFAULT NEWSEQUENTIALID(),
    customer_type   TINYINT         NOT NULL,      -- 1=Individual, 2=Company
    display_name    NVARCHAR(200)   NOT NULL,
    display_name_ar NVARCHAR(200)   NULL,
    email           NVARCHAR(200)   NULL,
    phone           NVARCHAR(30)    NULL,
    normalized_phone NVARCHAR(30)   NULL,
    tax_number      NVARCHAR(50)    NULL,
    national_id     NVARCHAR(20)    NULL,
    notes           NVARCHAR(2000)  NULL,
    preferred_language CHAR(2)      NOT NULL CONSTRAINT DF_customers_lang DEFAULT 'ar',
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_customers_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    is_deleted      BIT             NOT NULL CONSTRAINT DF_customers_deleted DEFAULT 0,
    deleted_at      DATETIME2(3)    NULL,
    deleted_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_customers PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_customers_public_id UNIQUE (public_id),
    CONSTRAINT CK_customers_type CHECK (customer_type IN (1, 2))
);
GO

CREATE TABLE customers.customer_branch_accounts (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    customer_id     BIGINT          NOT NULL,
    branch_id       BIGINT          NOT NULL,
    credit_limit    DECIMAL(19,4)   NOT NULL CONSTRAINT DF_cba_credit DEFAULT 0,
    balance         DECIMAL(19,4)   NOT NULL CONSTRAINT DF_cba_balance DEFAULT 0,  -- positive = owes us
    is_active       BIT             NOT NULL CONSTRAINT DF_cba_active DEFAULT 1,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_cba_created DEFAULT SYSUTCDATETIME(),
    updated_at      DATETIME2(3)    NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_customer_branch_accounts PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_cba_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_cba_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT UX_cba_customer_branch UNIQUE (customer_id, branch_id)
);
GO

CREATE TABLE customers.customer_notes (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    customer_id     BIGINT          NOT NULL,
    branch_id       BIGINT          NULL,
    note_text       NVARCHAR(2000)  NOT NULL,
    is_pinned       BIT             NOT NULL CONSTRAINT DF_cn_pinned DEFAULT 0,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_cn_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    is_deleted      BIT             NOT NULL CONSTRAINT DF_cn_deleted DEFAULT 0,
    CONSTRAINT PK_customer_notes PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_cn_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_cn_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_cn_user FOREIGN KEY (created_by) REFERENCES auth.users(id)
);
GO

CREATE TABLE customers.customer_addresses (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    customer_id     BIGINT          NOT NULL,
    address_type    TINYINT         NOT NULL CONSTRAINT DF_ca_type DEFAULT 1, -- 1=Billing, 2=Shipping
    line1           NVARCHAR(300)   NOT NULL,
    line2           NVARCHAR(300)   NULL,
    city            NVARCHAR(100)   NULL,
    region          NVARCHAR(100)   NULL,
    postal_code     NVARCHAR(20)    NULL,
    country_code    CHAR(2)         NOT NULL CONSTRAINT DF_ca_country DEFAULT 'SA',
    is_default      BIT             NOT NULL CONSTRAINT DF_ca_default DEFAULT 0,
    CONSTRAINT PK_customer_addresses PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_ca_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id)
);
GO

-- ─── Vehicles ───────────────────────────────────────────────────────────────

CREATE TABLE vehicles.makes (
    id              INT             IDENTITY(1,1) NOT NULL,
    name            NVARCHAR(100)   NOT NULL,
    name_ar         NVARCHAR(100)   NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_makes_active DEFAULT 1,
    CONSTRAINT PK_makes PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_makes_name UNIQUE (name)
);
GO

CREATE TABLE vehicles.models (
    id              INT             IDENTITY(1,1) NOT NULL,
    make_id         INT             NOT NULL,
    name            NVARCHAR(100)   NOT NULL,
    name_ar         NVARCHAR(100)   NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_models_active DEFAULT 1,
    CONSTRAINT PK_models PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_models_make FOREIGN KEY (make_id) REFERENCES vehicles.makes(id),
    CONSTRAINT UX_models_make_name UNIQUE (make_id, name)
);
GO

CREATE TABLE vehicles.vehicles (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_vehicles_public_id DEFAULT NEWSEQUENTIALID(),
    customer_id     BIGINT          NOT NULL,
    make_id         INT             NULL,
    model_id        INT             NULL,
    make_name       NVARCHAR(100)   NULL,          -- denormalized fallback
    model_name      NVARCHAR(100)   NULL,
    model_year      SMALLINT        NULL,
    plate_number    NVARCHAR(20)    NOT NULL,
    normalized_plate NVARCHAR(20)   NOT NULL,
    plate_region    NVARCHAR(50)    NULL,          -- e.g. Riyadh plate code
    vin             NVARCHAR(17)    NULL,
    color           NVARCHAR(50)    NULL,
    fuel_type       TINYINT         NULL,          -- 1=Gasoline, 2=Diesel, 3=Hybrid, 4=Electric
    transmission    TINYINT         NULL,          -- 1=Manual, 2=Automatic
    current_mileage INT             NULL,
    last_service_mileage INT        NULL,
    last_oil_change_mileage INT     NULL,
    last_oil_change_date DATE       NULL,
    recommended_oil_interval_km INT NULL CONSTRAINT DF_veh_oil_km DEFAULT 5000,
    recommended_oil_interval_days INT NULL CONSTRAINT DF_veh_oil_days DEFAULT 180,
    notes           NVARCHAR(2000)  NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_vehicles_active DEFAULT 1,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_vehicles_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    is_deleted      BIT             NOT NULL CONSTRAINT DF_vehicles_deleted DEFAULT 0,
    deleted_at      DATETIME2(3)    NULL,
    deleted_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_vehicles PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_vehicles_public_id UNIQUE (public_id),
    CONSTRAINT FK_vehicles_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_vehicles_make FOREIGN KEY (make_id) REFERENCES vehicles.makes(id),
    CONSTRAINT FK_vehicles_model FOREIGN KEY (model_id) REFERENCES vehicles.models(id)
);
GO

CREATE TABLE vehicles.mileage_logs (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    vehicle_id      BIGINT          NOT NULL,
    branch_id       BIGINT          NOT NULL,
    mileage         INT             NOT NULL,
    source_type     NVARCHAR(50)    NOT NULL,      -- visit, service_order, manual
    source_id       BIGINT          NULL,
    recorded_at     DATETIME2(3)    NOT NULL CONSTRAINT DF_ml_recorded DEFAULT SYSUTCDATETIME(),
    recorded_by     BIGINT          NOT NULL,
    CONSTRAINT PK_mileage_logs PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_ml_vehicle FOREIGN KEY (vehicle_id) REFERENCES vehicles.vehicles(id),
    CONSTRAINT FK_ml_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_ml_user FOREIGN KEY (recorded_by) REFERENCES auth.users(id),
    CONSTRAINT CK_ml_mileage CHECK (mileage >= 0)
);
GO

-- Customer indexes
CREATE INDEX ix_customers_display_name ON customers.customers (display_name) WHERE is_deleted = 0;
CREATE INDEX ix_customers_normalized_phone ON customers.customers (normalized_phone) WHERE is_deleted = 0 AND normalized_phone IS NOT NULL;
CREATE INDEX ix_customers_email ON customers.customers (email) WHERE is_deleted = 0 AND email IS NOT NULL;
CREATE INDEX ix_customers_tax_number ON customers.customers (tax_number) WHERE is_deleted = 0 AND tax_number IS NOT NULL;
CREATE INDEX ix_cba_branch_balance ON customers.customer_branch_accounts (branch_id, balance) WHERE is_active = 1;
CREATE INDEX ix_customer_notes_customer ON customers.customer_notes (customer_id, created_at DESC) WHERE is_deleted = 0;

-- Vehicle indexes
CREATE UNIQUE INDEX ux_vehicles_plate_active ON vehicles.vehicles (normalized_plate) WHERE is_deleted = 0;
CREATE INDEX ix_vehicles_customer ON vehicles.vehicles (customer_id) WHERE is_deleted = 0;
CREATE INDEX ix_vehicles_vin ON vehicles.vehicles (vin) WHERE is_deleted = 0 AND vin IS NOT NULL;
CREATE INDEX ix_vehicles_make_model ON vehicles.vehicles (make_id, model_id) WHERE is_deleted = 0;
CREATE INDEX ix_mileage_logs_vehicle ON vehicles.mileage_logs (vehicle_id, recorded_at DESC);
GO

PRINT '003-customers-vehicles.sql completed.';
GO
