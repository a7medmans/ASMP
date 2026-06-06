/*
  009 — Notifications: templates, in-app, deliveries, schedules
*/
SET NOCOUNT ON;
GO

CREATE TABLE notifications.notification_templates (
    id              INT             IDENTITY(1,1) NOT NULL,
    code            NVARCHAR(50)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    notification_type TINYINT       NOT NULL,
    channel         TINYINT         NOT NULL,  -- 1=InApp, 2=Email, 3=WhatsApp
    subject_template NVARCHAR(500)  NULL,
    body_template   NVARCHAR(MAX)   NOT NULL,
    is_active       BIT             NOT NULL CONSTRAINT DF_nt_active DEFAULT 1,
    sort_order      INT             NOT NULL CONSTRAINT DF_nt_sort DEFAULT 0,
    CONSTRAINT PK_notification_templates PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_nt_code_channel UNIQUE (code, channel)
);
GO

CREATE TABLE notifications.notifications (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    public_id       UNIQUEIDENTIFIER NOT NULL CONSTRAINT DF_notif_public_id DEFAULT NEWSEQUENTIALID(),
    branch_id       BIGINT          NULL,
    user_id         BIGINT          NULL,
    customer_id     BIGINT          NULL,
    vehicle_id      BIGINT          NULL,
    notification_type TINYINT       NOT NULL,
    channel         TINYINT         NOT NULL,
    priority        TINYINT         NOT NULL CONSTRAINT DF_notif_priority DEFAULT 2,
    title           NVARCHAR(300)   NOT NULL,
    body            NVARCHAR(MAX)   NOT NULL,
    reference_type  NVARCHAR(50)    NULL,
    reference_id    BIGINT          NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_notif_status DEFAULT 1,
    read_at         DATETIME2(3)    NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_notif_created DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_notifications PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_notif_public_id UNIQUE (public_id)
);
GO

CREATE TABLE notifications.deliveries (
    id              BIGINT          IDENTITY(1,1) NOT NULL,
    notification_id BIGINT          NOT NULL,
    channel         TINYINT         NOT NULL,
    recipient       NVARCHAR(200)   NOT NULL,
    status          TINYINT         NOT NULL CONSTRAINT DF_del_status DEFAULT 1,
    provider_ref    NVARCHAR(200)   NULL,
    error_message   NVARCHAR(1000)  NULL,
    sent_at         DATETIME2(3)    NULL,
    created_at      DATETIME2(3)    NOT NULL CONSTRAINT DF_del_created DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_deliveries PRIMARY KEY CLUSTERED (id),
    CONSTRAINT FK_del_notification FOREIGN KEY (notification_id) REFERENCES notifications.notifications(id)
);
GO

CREATE TABLE notifications.scheduled_jobs (
    id              INT             IDENTITY(1,1) NOT NULL,
    job_code        NVARCHAR(50)    NOT NULL,
    name            NVARCHAR(200)   NOT NULL,
    name_ar         NVARCHAR(200)   NULL,
    interval_minutes INT            NOT NULL CONSTRAINT DF_job_interval DEFAULT 60,
    is_enabled      BIT             NOT NULL CONSTRAINT DF_job_enabled DEFAULT 1,
    last_run_at     DATETIME2(3)    NULL,
    next_run_at     DATETIME2(3)    NULL,
    last_status     TINYINT         NULL,
    last_message    NVARCHAR(500)   NULL,
    CONSTRAINT PK_scheduled_jobs PRIMARY KEY CLUSTERED (id),
    CONSTRAINT UX_job_code UNIQUE (job_code)
);
GO
