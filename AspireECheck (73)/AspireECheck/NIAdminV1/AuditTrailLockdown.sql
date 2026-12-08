-- ============================================================================
-- Signing-audit-trail DB-level lockdown (dbo.SigningRequests / SigningRequestSteps
-- / SigningRequestEvents - see NIAdminV1/Identity/Models/SequentialSigning.cs).
--
-- WHY TRIGGERS, NOT DENY: NIAdminV1's Identity_Connection connects as "sa", a
-- sysadmin-role login. SQL Server skips permission checks (including DENY) for
-- sysadmin members entirely, so a plain "DENY UPDATE/DELETE ... TO [sa]" would
-- compile and sit there doing nothing while the app runs as sa - it would look
-- like protection with none. An INSTEAD OF trigger is procedural logic that
-- fires on every DELETE/UPDATE regardless of who issued it, including sa; the
-- only way around it is to explicitly run ALTER TABLE ... DISABLE TRIGGER
-- first, which is a loud, deliberate, separately-visible action rather than an
-- accident of a normal app query.
--
-- SCOPE, matched to what the app's own code actually does (confirmed by
-- reading SequentialSigningService.cs - no code path deletes any of these
-- three tables' rows, ever; SweepExpiredAsync only marks a request Expired):
--   SigningRequestEvents : never updated OR deleted by the app -> block both.
--   SigningRequestSteps  : updated on Sign/Decline (Status/ActedAt/etc,
--                          perfectly normal) but never deleted -> block DELETE only.
--   SigningRequests      : updated throughout its lifecycle (Status,
--                          NextStepIndex, PartialSignedCmsBase64, CompletedAt,
--                          SubmitResult, ...) but never deleted -> block DELETE only.
--
-- Run this once against the target database (ESSTEST3 per appsettings.json's
-- Identity_Connection) in SSMS / Azure Data Studio / sqlcmd. It only adds three
-- triggers - no data is touched, no app restart required, safe to run live.
-- ============================================================================

IF OBJECT_ID('dbo.trg_SigningRequestEvents_BlockUpdateDelete', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SigningRequestEvents_BlockUpdateDelete;
GO
CREATE TRIGGER dbo.trg_SigningRequestEvents_BlockUpdateDelete
ON dbo.SigningRequestEvents
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR('SigningRequestEvents is an append-only audit trail (signing non-repudiation log): UPDATE/DELETE is blocked by design. See AuditTrailLockdown.sql.', 16, 1);
    ROLLBACK TRANSACTION;
END;
GO

IF OBJECT_ID('dbo.trg_SigningRequestSteps_BlockDelete', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SigningRequestSteps_BlockDelete;
GO
CREATE TRIGGER dbo.trg_SigningRequestSteps_BlockDelete
ON dbo.SigningRequestSteps
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR('SigningRequestSteps must never be deleted - it is part of the signing non-repudiation audit trail. Updates (Status/ActedAt/etc) are unaffected by this trigger. See AuditTrailLockdown.sql.', 16, 1);
    ROLLBACK TRANSACTION;
END;
GO

IF OBJECT_ID('dbo.trg_SigningRequests_BlockDelete', 'TR') IS NOT NULL
    DROP TRIGGER dbo.trg_SigningRequests_BlockDelete;
GO
CREATE TRIGGER dbo.trg_SigningRequests_BlockDelete
ON dbo.SigningRequests
INSTEAD OF DELETE
AS
BEGIN
    SET NOCOUNT ON;
    RAISERROR('SigningRequests must never be deleted - it is the signed-check audit trail. Mark it Cancelled/Expired instead. Updates are unaffected by this trigger. See AuditTrailLockdown.sql.', 16, 1);
    ROLLBACK TRANSACTION;
END;
GO

-- ---------------------------------------------------------------------------
-- Verify: should list exactly these 3, each is_instead_of_trigger = 1.
-- ---------------------------------------------------------------------------
SELECT t.name AS TriggerName, OBJECT_NAME(t.parent_id) AS TableName, t.is_instead_of_trigger, t.is_disabled
FROM sys.triggers t
WHERE t.name IN ('trg_SigningRequestEvents_BlockUpdateDelete', 'trg_SigningRequestSteps_BlockDelete', 'trg_SigningRequests_BlockDelete');

-- ---------------------------------------------------------------------------
-- To temporarily lift this (e.g. for a deliberate test-data purge on ESSTEST3),
-- disable then re-enable explicitly - never leave it disabled:
--   ALTER TABLE dbo.SigningRequestEvents DISABLE TRIGGER trg_SigningRequestEvents_BlockUpdateDelete;
--   ALTER TABLE dbo.SigningRequestEvents ENABLE TRIGGER trg_SigningRequestEvents_BlockUpdateDelete;
-- (same pattern for the other two tables/triggers)
-- ---------------------------------------------------------------------------
