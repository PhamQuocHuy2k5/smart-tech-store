/* SMART TECH STORE V0.8 – checkout idempotency schema upgrade.
   Run once on the EXISTING SmartTechStore database, AFTER taking a backup.
   New databases created from the V0.8 EF model already contain this column/index.
   This script does not modify existing order amounts or inventory quantities.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Orders', 'ClientRequestId') IS NULL
BEGIN
    ALTER TABLE dbo.Orders ADD ClientRequestId nvarchar(36) NULL;
END;
IF NOT EXISTS (
 SELECT 1 FROM sys.indexes
 WHERE object_id = OBJECT_ID('dbo.Orders') AND name = 'IX_Orders_UserId_ClientRequestId'
)
BEGIN
    CREATE UNIQUE INDEX IX_Orders_UserId_ClientRequestId
    ON dbo.Orders (UserId, ClientRequestId)
    WHERE ClientRequestId IS NOT NULL;
END;
COMMIT TRANSACTION;
