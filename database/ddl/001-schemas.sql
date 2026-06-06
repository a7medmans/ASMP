/*
  001 — Create schemas (module boundaries)
*/
SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'branches')    EXEC('CREATE SCHEMA branches');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'auth')        EXEC('CREATE SCHEMA auth');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'customers')   EXEC('CREATE SCHEMA customers');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'vehicles')    EXEC('CREATE SCHEMA vehicles');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'workshop')   EXEC('CREATE SCHEMA workshop');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'products')    EXEC('CREATE SCHEMA products');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'inventory')   EXEC('CREATE SCHEMA inventory');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'sales')       EXEC('CREATE SCHEMA sales');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'purchases')  EXEC('CREATE SCHEMA purchases');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'payments')    EXEC('CREATE SCHEMA payments');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'expenses')    EXEC('CREATE SCHEMA expenses');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'accounting')  EXEC('CREATE SCHEMA accounting');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'audit')       EXEC('CREATE SCHEMA audit');
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'reports')     EXEC('CREATE SCHEMA reports');
GO

PRINT '001-schemas.sql completed.';
GO
