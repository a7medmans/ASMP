/*
================================================================================
  ASMP — Automotive Service Management Platform
  SQL Server Database Schema — Master Bootstrap
  Version: 1.0
  Run order: 001 → 002 → … → 008
================================================================================
  Conventions:
    - snake_case identifiers
    - BIGINT IDENTITY primary keys (internal)
    - UNIQUEIDENTIFIER public_id (API-facing)
    - DATETIME2(3) UTC timestamps
    - DECIMAL(19,4) for monetary values
    - ROWVERSION for optimistic concurrency
    - Schema-per-module isolation
================================================================================
*/

SET NOCOUNT ON;
GO

-- Ensure database context (adjust name for your environment)
-- USE [ASMP];
-- GO

PRINT 'ASMP schema bootstrap — run individual numbered scripts in order.';
GO
