/*
  Run all DDL scripts in order.
  Usage (sqlcmd):
    sqlcmd -S localhost -d ASMP -i database/ddl/run-all.sql
*/
:r 001-schemas.sql
:r 002-branches-auth.sql
:r 003-customers-vehicles.sql
:r 004-workshop.sql
:r 005-products-inventory.sql
:r 006-sales-purchases-payments.sql
:r 007-expenses-accounting.sql
:r 008-audit-reports.sql

PRINT '================================================================';
PRINT ' ASMP database schema deployed successfully.';
PRINT ' Tables: ~55 | Schemas: 15 | Indexes: ~80+';
PRINT '================================================================';
GO
