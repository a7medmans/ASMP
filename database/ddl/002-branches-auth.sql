/*
  002 — Branches + Authentication
*/
SET NOCOUNT ON;
GO

-- ─── Branches ───────────────────────────────────────────────────────────────

CREATE TABLE branches.branches (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_branches_public_id DEFAULT NEWSEQUENTIALID(),
    code            NVARCHAR(20)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    phone           NVARCHAR(30)    NULL,
    email           NVARCHAR(200)   NULL,
    address_line1   NVARCHAR(300)   NULL,
    city            NVARCHAR(100)   NULL,
    region          NVARCHAR(100)   NULL,
    postal_code     NVARCHAR(20)    NULL,
    country_code    CHAR(2)         NOT NULL CONSTRAINT DF_branches_country DEFAULT 'SA',
    tax_number      NVARCHAR(50)    NULL,          -- branch CR / VAT registration
    timezone        NVARCHAR(50)    NOT NULL CONSTRAINT DF_branches_tz DEFAULT 'Arab Standard Time',
    is_active       BIT             NOT NULL CONSTRAINT DF_branches_active DEFAULT 1,
    is_head_office  BIT             NOT NULL CONSTRAINT DF_branches_ho DEFAULT 0,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_branches_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_branches PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_branches_public_id UNIQUE (public_id),
    CONSTRAINT UX_branches_code UNIQUE (code)
);
GO

CREATE TABLE branches.branch_settings (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    branch_id       BIGINT          NOT NULL,
    setting_key     NVARCHAR(100)   NOT NULL,
    setting_value   NVARCHAR(MAX)   NOT NULL,
    updated_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_branch_settings_updated DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_branch_settings PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_branch_settings_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id),
    CONSTRAINT UX_branch_settings_key UNIQUE (branch_id, setting_key)
);
GO

-- ─── Auth ───────────────────────────────────────────────────────────────────

CREATE TABLE auth.roles (
    id              TINYINT         NOT NULL,
    code            NVARCHAR(50)    NOT NULL,
    name            NVARCHAR(100)   NOT NULL,
    name_ar         NVARCHAR(100)   NULL,
    description     NVARCHAR(500)   NULL,
    is_system       BIT             NOT NULL CONSTRAINT DF_roles_system DEFAULT 0,
    CONSTRAINT PK_roles PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_roles_code UNIQUE (code)
);
GO

CREATE TABLE auth.permissions (
    id              INT             IDENTITY(1,1) NOT NULL,
    code            NVARCHAR(100)   NOT NULL,      -- e.g. customers:read, sales:*
    module          NVARCHAR(50)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    CONSTRAINT PK_permissions PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_permissions_code UNIQUE (code)
);
GO

CREATE TABLE auth.role_permissions (
    role_id         TINYINT         NOT NULL,
    permission_id   INT             NOT NULL,
    CONSTRAINT PK_role_permissions PRIMARY KEY CLUSTERED (role_id, permission_id),
    CONSTRAINT FK_rp_role FOREIGN KEY (role_id) REFERENCES auth.roles(id),
    CONSTRAINT FK_rp_permission FOREIGN KEY (permission_id) REFERENCES auth.permissions(id)
);
GO

CREATE TABLE auth.users (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_users_public_id DEFAULT NEWSEQUENTIALID(),
    username        NVARCHAR(64)    NOT NULL,
    email           NVARCHAR(200)   NOT NULL,
    full_name       NVARCHAR(200)   NOT NULL,
    full_name_ar    NVARCHAR(200)   NULL,
    password_hash   NVARCHAR(512)   NOT NULL,
    password_salt   NVARCHAR(256)   NOT NULL,
    role_id         TINYINT         NOT NULL,
    default_branch_id BIGINT        NULL,
    phone           NVARCHAR(30)    NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_users_active DEFAULT 1,
    is_global_admin BIT             NOT NULL CONSTRAINT DF_users_global DEFAULT 0,
    last_login_at   DATETIME2(3)    NULL,
    failed_login_attempts INT       NOT NULL CONSTRAINT DF_users_failed DEFAULT 0,
    locked_until    DATETIME2(3)    NULL,
    password_changed_at DATETIME2(3) NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_users_created DEFAULT SYSUTCDATETIME(),
    created_by      BIGINT          NULL,
    updated_at      DATETIME2(3)    NULL,
    updated_by      BIGINT          NULL,
    is_deleted      BIT             NOT NULL CONSTRAINT DF_users_deleted DEFAULT 0,
    deleted_at      DATETIME2(3)    NULL,
    deleted_by      BIGINT          NULL,
    row_version     ROWVERSION      NOT NULL,
    CONSTRAINT PK_users PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_users_public_id UNIQUE (public_id),
    CONSTRAINT UX_users_username UNIQUE (username),
    CONSTRAINT UX_users_email UNIQUE (email),
    CONSTRAINT FK_users_role FOREIGN KEY (role_id) REFERENCES auth.roles(id),
    CONSTRAINT FK_users_default_branch FOREIGN KEY (default_branch_id) REFERENCES branches.branches(id)
);
GO

CREATE TABLE auth.user_branches (
    user_id         BIGINT          NOT NULL,
    branch_id       BIGINT          NOT NULL,
    is_default      BIT             NOT NULL CONSTRAINT DF_ub_default DEFAULT 0,
    granted_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_ub_granted DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_user_branches PRIMARY KEY CLUSTERED (user_id, branch_id),
    CONSTRAINT FK_ub_user FOREIGN KEY (user_id) REFERENCES auth.users(id),
    CONSTRAINT FK_ub_branch FOREIGN KEY (branch_id) REFERENCES branches.branches(id)
);
GO

CREATE TABLE auth.refresh_tokens (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    user_id         BIGINT          NOT NULL,
    token_hash      NVARCHAR(256)   NOT NULL,
    expires_at      DATETIME2(3)    NOT NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_rt_created DEFAULT SYSUTCDATETIME(),
    created_by_ip   NVARCHAR(45)    NULL,
    revoked_at      DATETIME2(3)    NULL,
    replaced_by_id  BIGINT          NULL,
    CONSTRAINT PK_refresh_tokens PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_rt_user FOREIGN KEY (user_id) REFERENCES auth.users(id),
    CONSTRAINT UX_rt_token_hash UNIQUE (token_hash)
);
GO

-- Seed system roles
INSERT INTO auth.roles (id, code, name, name_ar, is_system) VALUES
(1, 'Admin',     'System Administrator', N'مدير النظام',  1),
(2, 'Manager',   'Branch Manager',       N'مدير الفرع',   1),
(3, 'Cashier',   'Cashier',              N'أمين الصندوق', 1),
(4, 'Technician','Technician',           N'فني',          1),
(5, 'Viewer',    'Read-only Viewer',     N'مشاهد',        1);
GO

CREATE INDEX ix_users_role_id ON auth.users (role_id) WHERE is_deleted = 0;
CREATE INDEX ix_users_default_branch ON auth.users (default_branch_id) WHERE is_deleted = 0;
CREATE INDEX ix_refresh_tokens_user ON auth.refresh_tokens (user_id, expires_at) WHERE revoked_at IS NULL;
GO

PRINT '002-branches-auth.sql completed.';
GO
