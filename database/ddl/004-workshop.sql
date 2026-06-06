/*
  004 — Workshop: Visits + Service Orders + Bays + Inspections
  Designed for multi-bay, multi-technician scalability
*/
SET NOCOUNT ON;
GO

CREATE TABLE workshop.bays (
    id              INT             IDENTITY(1,1) NOT NULL,
    branch_id       BIGINT          NOT NULL,
    bay_number      TINYINT         NOT NULL,
    name            NVARCHAR(100)   NOT NULL,
    bay_type        TINYINT         NOT NULL CONSTRAINT DF_bays_type DEFAULT 1, -- 1=General, 2=QuickLube, 3=Body, 4=Diagnostic
    is_active       BIT             NOT NULL CONSTRAINT DF_bays_active DEFAULT 1,
    sort_order      TINYINT         NOT NULL CONSTRAINT DF_bays_sort DEFAULT 0,
    CONSTRAINT PK_bays PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_bays_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT UX_bays_branch_number UNIQUE (branch_id, bay_number)
);
GO

CREATE TABLE workshop.visits (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_visits_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    customer_id     BIGINT          NOT NULL,
    vehicle_id      BIGINT          NOT NULL,
    visit_number    NVARCHAR(30)    NOT NULL,      -- branch-scoped sequential: RYD-2026-00042
    check_in_at     DATETIME2(3)    NOT NULL CONSTRAINT DF_visits_checkin DEFAULT SYSUTCDATETIME(),
    check_out_at    DATETIME2(3)    NULL,
    mileage_in      INT             NULL,
    fuel_level      TINYINT         NULL,          -- 0-100 percent
    customer_complaint NVARCHAR(2000) NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_visits_status DEFAULT 1,
    -- 1=CheckedIn, 2=InProgress, 3=AwaitingApproval, 4=Completed, 5=Cancelled
    assigned_advisor_id BIGINT      NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_visits_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_visits PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_visits_public_id UNIQUE (public_id),
    CONSTRAINT UX_visits_number UNIQUE (branch_id, visit_number),
    CONSTRAINT FK_visits_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_visits_customer FOREIGN KEY (customer_id) REFERENCES customers.customers(id),
    CONSTRAINT FK_visits_vehicle FOREIGN KEY (vehicle_id) REFERENCES vehicles.vehicles(id),
    CONSTRAINT FK_visits_advisor FOREIGN KEY (assigned_advisor_id) REFERENCES auth.users(id),
    CONSTRAINT FK_visits_created_by FOREIGN KEY (created_by) REFERENCES auth.users(id)
);
GO

CREATE TABLE workshop.service_orders (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_so_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NOT NULL,
    visit_id        BIGINT          NOT NULL,
    order_number    NVARCHAR(30)    NOT NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_so_status DEFAULT 1,
    -- 1=Draft, 2=Scheduled, 3=InProgress, 4=AwaitingParts, 5=AwaitingApproval
    -- 6=QualityCheck, 7=Completed, 8=Invoiced, 9=Cancelled
    priority        TINYINT         NOT NULL CONSTRAINT DF_so_priority DEFAULT 2, -- 1=Urgent, 2=Normal, 3=Low
    bay_id          INT             NULL,
    assigned_technician_id BIGINT   NULL,
    promised_at     DATETIME2(3)    NULL,
    started_at      DATETIME2(3)    NULL,
    completed_at    DATETIME2(3)    NULL,
    labor_total     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_so_labor DEFAULT 0,
    parts_total     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_so_parts DEFAULT 0,
    discount_amount DECIMAL(19,4)   NOT NULL CONSTRAINT DF_so_discount DEFAULT 0,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_so_tax DEFAULT 0,
    grand_total     DECIMAL(19,4)   NOT NULL CONSTRAINT DF_so_grand DEFAULT 0,
    customer_approved_at DATETIME2(3) NULL,
    customer_approval_token NVARCHAR(100) NULL,
    sales_invoice_id BIGINT         NULL,          -- set when invoiced
    notes           NVARCHAR(2000)  NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_so_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NOT NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_service_orders PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_so_public_id UNIQUE (public_id),
    CONSTRAINT UX_so_number UNIQUE (branch_id, order_number),
    CONSTRAINT FK_so_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT FK_so_visit FOREIGN KEY (visit_id) REFERENCES workshop.visits(id),
    CONSTRAINT FK_so_bay FOREIGN KEY (bay_id) REFERENCES workshop.bays(id),
    CONSTRAINT FK_so_technician FOREIGN KEY (assigned_technician_id) REFERENCES auth.users(id),
    CONSTRAINT FK_so_created_by FOREIGN KEY (created_by) REFERENCES auth.users(id)
);
GO

CREATE TABLE workshop.service_order_lines (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    service_order_id BIGINT         NOT NULL,
    line_type       TINYINT         NOT NULL,      -- 1=Labor/Service, 2=Part
    product_id      BIGINT          NULL,          -- FK added after products table
    service_code    NVARCHAR(50)    NULL,
    description     NVARCHAR(500)   NOT NULL,
    quantity        DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sol_qty DEFAULT 1,
    unit_price      DECIMAL(19,4)   NOT NULL,
    discount_amount DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sol_discount DEFAULT 0,
    tax_rate        DECIMAL(5,2)    NOT NULL CONSTRAINT DF_sol_tax_rate DEFAULT 15.00,
    tax_amount      DECIMAL(19,4)   NOT NULL CONSTRAINT DF_sol_tax DEFAULT 0,
    line_total      DECIMAL(19,4)   NOT NULL,
    technician_id   BIGINT          NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_sol_status DEFAULT 1, -- 1=Pending, 2=InProgress, 3=Done
    sort_order      INT             NOT NULL CONSTRAINT DF_sol_sort DEFAULT 0,
    inventory_ledger_id BIGINT      NULL,          -- set when part consumed
    CONSTRAINT PK_service_order_lines PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_sol_so FOREIGN KEY (service_order_id) REFERENCES workshop.service_orders(id),
    CONSTRAINT FK_sol_technician FOREIGN KEY (technician_id) REFERENCES auth.users(id),
    CONSTRAINT CK_sol_type CHECK (line_type IN (1, 2))
);
GO

CREATE TABLE workshop.service_order_status_history (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    service_order_id BIGINT         NOT NULL,
    from_status     TINYINT         NULL,
    to_status       TINYINT         NOT NULL,
    changed_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_sosh_changed DEFAULT SYSUTCDATETIME(),
    changed_by      BIGINT          NOT NULL,
    notes           NVARCHAR(500)   NULL,
    CONSTRAINT PK_so_status_history PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_sosh_so FOREIGN KEY (service_order_id) REFERENCES workshop.service_orders(id),
    CONSTRAINT FK_sosh_user FOREIGN KEY (changed_by) REFERENCES auth.users(id)
);
GO

CREATE TABLE workshop.labor_timesheets (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    service_order_id BIGINT         NOT NULL,
    service_order_line_id BIGINT    NULL,
    technician_id   BIGINT          NOT NULL,
    started_at      DATETIME2(3)    NOT NULL,
    ended_at        DATETIME2(3)    NULL,
    duration_minutes AS (DATEDIFF(MINUTE, started_at, ISNULL(ended_at, SYSUTCDATETIME()))),
    hourly_rate     DECIMAL(19,4)   NULL,
    notes           NVARCHAR(500)   NULL,
    CONSTRAINT PK_labor_timesheets PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_lt_so FOREIGN KEY (service_order_id) REFERENCES workshop.service_orders(id),
    CONSTRAINT FK_lt_line FOREIGN KEY (service_order_line_id) REFERENCES workshop.service_order_lines(id),
    CONSTRAINT FK_lt_technician FOREIGN KEY (technician_id) REFERENCES auth.users(id)
);
GO

CREATE TABLE workshop.inspection_templates (
    id              INT             IDENTITY(1,1) NOT NULL,
    branch_id       BIGINT          NULL,          -- NULL = org-wide template
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    vehicle_category TINYINT        NULL,          -- optional filter
    is_active       BIT             NOT NULL CONSTRAINT DF_it_active DEFAULT 1,
    sort_order      INT             NOT NULL CONSTRAINT DF_it_sort DEFAULT 0,
    CONSTRAINT PK_inspection_templates PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_it_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id)
);
GO

CREATE TABLE workshop.inspection_template_items (
    id              INT             IDENTITY(1,1) NOT NULL,
    template_id     INT             NOT NULL,
    category        NVARCHAR(100)   NOT NULL,      -- Brakes, Engine, Tires…
    item_name       NVARCHAR(200)   NOT NULL,
    item_name_ar    NVARCHAR(200)   NULL,
    sort_order      INT             NOT NULL CONSTRAINT DF_iti_sort DEFAULT 0,
    CONSTRAINT PK_inspection_template_items PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_iti_template FOREIGN KEY (template_id) REFERENCES workshop.inspection_templates(id)
);
GO

CREATE TABLE workshop.inspections (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    visit_id        BIGINT          NOT NULL,
    service_order_id BIGINT         NULL,
    template_id     INT             NOT NULL,
    inspected_by    BIGINT          NOT NULL,
    inspected_at    DATETIME2(3)    NOT NULL CONSTRAINT DF_insp_at DEFAULT SYSUTCDATETIME(),
    overall_notes   NVARCHAR(2000)  NULL,
    CONSTRAINT PK_inspections PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_insp_visit FOREIGN KEY (visit_id) REFERENCES workshop.visits(id),
    CONSTRAINT FK_insp_so FOREIGN KEY (service_order_id) REFERENCES workshop.service_orders(id),
    CONSTRAINT FK_insp_template FOREIGN KEY (template_id) REFERENCES workshop.inspection_templates(id),
    CONSTRAINT FK_insp_user FOREIGN KEY (inspected_by) REFERENCES auth.users(id)
);
GO

CREATE TABLE workshop.inspection_results (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    inspection_id   BIGINT          NOT NULL,
    template_item_id INT            NOT NULL,
    result_status   TINYINT         NOT NULL,      -- 1=OK, 2=Attention, 3=Critical, 4=N/A
    notes           NVARCHAR(500)   NULL,
    photo_url       NVARCHAR(500)   NULL,
    CONSTRAINT PK_inspection_results PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_ir_inspection FOREIGN KEY (inspection_id) REFERENCES workshop.inspections(id),
    CONSTRAINT FK_ir_item FOREIGN KEY (template_item_id) REFERENCES workshop.inspection_template_items(id),
    CONSTRAINT UX_ir_inspection_item UNIQUE (inspection_id, template_item_id)
);
GO

-- Workshop indexes
CREATE INDEX ix_visits_branch_status ON workshop.visits (branch_id, status, check_in_at DESC);
CREATE INDEX ix_visits_customer ON workshop.visits (customer_id, check_in_at DESC);
CREATE INDEX ix_visits_vehicle ON workshop.visits (vehicle_id, check_in_at DESC);
CREATE INDEX ix_so_branch_status ON workshop.service_orders (branch_id, status, created_at DESC);
CREATE INDEX ix_so_dashboard ON workshop.service_orders (branch_id, bay_id, status) INCLUDE (assigned_technician_id, promised_at);
CREATE INDEX ix_so_visit ON workshop.service_orders (visit_id);
CREATE INDEX ix_so_technician ON workshop.service_orders (assigned_technician_id, status) WHERE status IN (2, 3, 4);
CREATE INDEX ix_sol_so ON workshop.service_order_lines (service_order_id, sort_order);
CREATE INDEX ix_lt_technician ON workshop.labor_timesheets (technician_id, started_at DESC);
CREATE INDEX ix_bays_branch ON workshop.bays (branch_id, is_active);
GO

PRINT '004-workshop.sql completed.';
GO
