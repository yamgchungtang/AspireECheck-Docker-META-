DECLARE @OrgCode nvarchar(50) = N'<your seeded OrgCode>';
DECLARE @OrgId bigint = (SELECT Id FROM dbo.Organizations WHERE OrgCode = @OrgCode);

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