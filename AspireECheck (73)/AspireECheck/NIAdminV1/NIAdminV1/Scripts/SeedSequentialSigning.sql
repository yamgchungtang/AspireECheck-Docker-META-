/* ============================================================================
   NIAdminV1 - seed data for sequential (multi-signer) organization signing
   Run AFTER:  dotnet ef database update  (migration "SequentialSigning").

   What it creates (idempotent: safe to run again, it updates instead of duplicating):
     1 organization + 1 check account + 3 signers in strict order
        0  Agent001      經辦     limit 10,000
        1  Super001      主管     unlimited
        2  MorrisChang   總經理   unlimited
   plus an organization admin account that manages the roster.

   PREREQUISITES (the script does NOT create logins):
     - The 4 user names below (OrgAdmin001 + the 3 signers) must already exist in AspNetUsers (create them with the
       normal AddUser flow so passwords/hashes are valid).
     - Each SIGNER needs a bound certificate (AspNetUserTokens: NIAdminV1 / ECheck).
       Section 3 lists who is still missing one; bind via "憑證代管簽章設定" in the web client.
   Edit the variables in section 0 to fit your environment.
   ============================================================================ */
SET NOCOUNT ON;
SET XACT_ABORT ON;

------------------------------------------------------------------------------
-- 0. Parameters
------------------------------------------------------------------------------
DECLARE @OrgCode       nvarchar(20)  = N'12345678';        -- e.g. unified business number
DECLARE @OrgName       nvarchar(100) = N'寶貝科技股份有限公司';
DECLARE @OrgAdminUser  nvarchar(256) = N'OrgAdmin001';     -- the organization's own account (manages roster, does not sign)

DECLARE @PayingBkCod   nvarchar(9)   = N'004007100';       -- 9 digits: paying bank code
DECLARE @DrwrAcctNo    nvarchar(16)  = N'123456789';       -- drawer account number

DECLARE @Signers TABLE (
    Ord        int,            -- strict signing order (0 signs first)
    UserName   nvarchar(256),
    RoleLabel  nvarchar(50),
    AmtLimit   decimal(18,0),  -- NULL = unlimited
    CanInit    bit
);
INSERT INTO @Signers (Ord, UserName, RoleLabel, AmtLimit, CanInit) VALUES
    (0, N'Agent001',    N'經辦',   10000, 1),
    (1, N'Super001',    N'主管',   NULL,  0),
    (2, N'MorrisChang', N'總經理', NULL,  0);

------------------------------------------------------------------------------
-- 1. Sanity: every referenced user must exist
------------------------------------------------------------------------------
-- STRING_AGG needs SQL Server 2017+ (compat level 130+); STUFF/FOR XML PATH works on older
-- versions too, so use that instead for broader compatibility.
DECLARE @missing nvarchar(max) = STUFF((
    SELECT N', ' + n.UserName
    FROM (SELECT @OrgAdminUser AS UserName UNION ALL SELECT UserName FROM @Signers) n
    WHERE NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers u WHERE u.UserName = n.UserName)
    FOR XML PATH(''), TYPE
).value('.', 'nvarchar(max)'), 1, 2, N'');
IF @missing IS NOT NULL
BEGIN
    RAISERROR(N'下列帳號不存在於 AspNetUsers，請先建立：%s', 16, 1, @missing);
    RETURN;
END

------------------------------------------------------------------------------
-- 2. Seed
------------------------------------------------------------------------------
BEGIN TRAN;

DECLARE @OrgAdminId nvarchar(450) = (SELECT Id FROM dbo.AspNetUsers WHERE UserName = @OrgAdminUser);

-- 2.1 Organization
IF NOT EXISTS (SELECT 1 FROM dbo.Organizations WHERE OrgCode = @OrgCode)
    INSERT INTO dbo.Organizations (OrgCode, Name, OrgUserId, IsActive, CreatedAt)
    VALUES (@OrgCode, @OrgName, @OrgAdminId, 1, SYSDATETIMEOFFSET());
ELSE
    UPDATE dbo.Organizations SET Name = @OrgName, OrgUserId = @OrgAdminId, IsActive = 1 WHERE OrgCode = @OrgCode;

DECLARE @OrgId bigint = (SELECT Id FROM dbo.Organizations WHERE OrgCode = @OrgCode);

-- 2.2 Check account (an account can belong to only one organization)
IF EXISTS (SELECT 1 FROM dbo.OrganizationAccounts
           WHERE PayingBkCod = @PayingBkCod AND DrwrAcctNo = @DrwrAcctNo AND OrganizationId <> @OrgId)
BEGIN
    ROLLBACK;
    RAISERROR(N'此付款帳號已綁定於另一個組織。', 16, 1);
    RETURN;
END
IF NOT EXISTS (SELECT 1 FROM dbo.OrganizationAccounts WHERE PayingBkCod = @PayingBkCod AND DrwrAcctNo = @DrwrAcctNo)
    INSERT INTO dbo.OrganizationAccounts (OrganizationId, PayingBkCod, DrwrAcctNo, IsActive)
    VALUES (@OrgId, @PayingBkCod, @DrwrAcctNo, 1);
ELSE
    UPDATE dbo.OrganizationAccounts SET IsActive = 1
    WHERE PayingBkCod = @PayingBkCod AND DrwrAcctNo = @DrwrAcctNo;

-- 2.3 Signers. Default order is unique per organization, so clear it first, then set it.
UPDATE dbo.OrganizationSigners SET DefaultOrder = NULL WHERE OrganizationId = @OrgId;

MERGE dbo.OrganizationSigners AS t
USING (SELECT s.Ord, s.RoleLabel, s.AmtLimit, s.CanInit, u.Id AS UserId
       FROM @Signers s JOIN dbo.AspNetUsers u ON u.UserName = s.UserName) AS src
   ON t.OrganizationId = @OrgId AND t.UserId = src.UserId
WHEN MATCHED THEN
    UPDATE SET RoleLabel = src.RoleLabel, AmountLimit = src.AmtLimit, CanInitiate = src.CanInit,
               DefaultOrder = src.Ord, IsActive = 1
WHEN NOT MATCHED THEN
    INSERT (OrganizationId, UserId, RoleLabel, AmountLimit, CanInitiate, DefaultOrder, IsActive, CreatedAt)
    VALUES (@OrgId, src.UserId, src.RoleLabel, src.AmtLimit, src.CanInit, src.Ord, 1, SYSDATETIMEOFFSET());

COMMIT;

------------------------------------------------------------------------------
-- 3. Verification
------------------------------------------------------------------------------
PRINT N'--- 組織與帳戶 ---';
SELECT o.Id, o.OrgCode, o.Name, admin.UserName AS OrgAdmin, a.PayingBkCod, a.DrwrAcctNo, a.IsActive AS AcctActive
FROM dbo.Organizations o
JOIN dbo.AspNetUsers admin ON admin.Id = o.OrgUserId
LEFT JOIN dbo.OrganizationAccounts a ON a.OrganizationId = o.Id
WHERE o.OrgCode = @OrgCode;

PRINT N'--- 預設簽署順序、額度與憑證綁定（HasCert = 0 者不能被選為簽署人） ---';
SELECT s.DefaultOrder AS Ord, u.UserName, s.RoleLabel,
       ISNULL(CONVERT(varchar(30), s.AmountLimit), N'不限') AS AmountLimit,
       s.CanInitiate,
       CASE WHEN t.Value IS NULL OR t.Value = N'' THEN 0 ELSE 1 END AS HasCert,
       CASE WHEN EXISTS (SELECT 1 FROM dbo.WebAuthnCredentials w WHERE w.UserId = u.Id) THEN 1 ELSE 0 END AS HasPasskey
FROM dbo.OrganizationSigners s
JOIN dbo.AspNetUsers u ON u.Id = s.UserId
LEFT JOIN dbo.AspNetUserTokens t
       ON t.UserId = u.Id AND t.LoginProvider = N'NIAdminV1' AND t.Name = N'ECheck'
WHERE s.OrganizationId = @OrgId AND s.IsActive = 1
ORDER BY CASE WHEN s.DefaultOrder IS NULL THEN 1 ELSE 0 END, s.DefaultOrder;

/* ----------------------------------------------------------------------------
   Optional: inspect a request while testing
     SELECT r.Id, r.CheckNo, r.Amount, r.Status, r.StatusDisplay, r.NextStepIndex, r.ExpiresAt
     FROM dbo.SigningRequests r ORDER BY r.CreatedAt DESC;

     SELECT st.[Order], st.SignerUserName, st.RoleLabel, st.Status, st.ActedAt, st.SignatureHashHex
     FROM dbo.SigningRequestSteps st WHERE st.SigningRequestId = '<request id>' ORDER BY st.[Order];

     SELECT e.At, e.Action, e.Detail FROM dbo.SigningRequestEvents e
     WHERE e.SigningRequestId = '<request id>' ORDER BY e.At;

   Optional: wipe test requests (keeps organizations/signers)
     DELETE FROM dbo.SigningRequestEvents; DELETE FROM dbo.SigningRequestSteps;
     DELETE FROM dbo.SigningRequests;      DELETE FROM dbo.UserNotifications;
   ---------------------------------------------------------------------------- */
